

namespace RetroMediaLab.Chips.Controllers.Sega.SMPC;


public sealed partial class Smpc
{

    private void IntbackStatus()
    {
        Span<byte> output = _state.Output;
        output[0] = (byte)(0x80 | (_state.ResetDisabled << 6));

        if (_state.RtcValid)
            _state.Rtc.AsSpan().CopyTo(output[1..]);
        else
        {
            long timestamp;
            if (_state.ClockSync)
                timestamp = (long)(_state.BaseTime + (ulong)_connections.FrameCounter() * 1001 / 60000);
            else
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            DateTimeOffset time = DateTimeOffset.FromUnixTimeSeconds(timestamp).ToLocalTime();
            output[1] = (byte)((time.Year / 1000 << 4) | (time.Year % 1000 / 100));
            output[2] = (byte)((time.Year % 100 / 10 << 4) | (time.Year % 10));
            output[3] = (byte)(((int)time.DayOfWeek << 4) | time.Month);
            output[4] = (byte)(((time.Day / 10) << 4) | (time.Day % 10));
            output[5] = (byte)(((time.Hour / 10) << 4) | (time.Hour % 10));
            output[6] = (byte)(((time.Minute / 10) << 4) | (time.Minute % 10));
            output[7] = (byte)(((time.Second / 10) << 4) | (time.Second % 10));
        }

        bool movieActive = _connections.MovieActive();
        if (movieActive)
        {
            const int year = 1900 + 0x62;
            const int noon = 43200;
            int totalSeconds = _connections.FrameCounter() / 60 + noon;
            int seconds = totalSeconds % 60;
            int minutes = (totalSeconds / 60) % 60;
            int hours = (totalSeconds / 60 / 60) % 24;
            output[1] = (byte)(((year / 1000) << 4) | (year % 1000 / 100));
            output[2] = (byte)(((year % 100 / 10) << 4) | (year % 10));
            output[3] = 0x41;
            output[4] = 1;
            output[5] = (byte)(((hours / 10) << 4) | (hours % 10));
            output[6] = (byte)(((minutes / 10) << 4) | (minutes % 10));
            output[7] = (byte)(((seconds / 10) << 4) | (seconds % 10));
        }

        output[8] = 0;
        output[9] = (byte)_state.RegionId;
        output[10] = (byte)(0x34 | (_state.DotSelect << 6) | (_state.MasterNmi << 3) |
            (_state.SystemReset << 1) | _state.SoundReset);
        output[11] = 0;
        for (int index = 0; index < 4; index++)
            output[12 + index] = _state.Smem[index];
        output[31] = 0x10;
    }

    private void IntbackPeripheral()
    {
        int portModes = _state.Registers[1] >> 4;
        if (_state.FirstPeripheral != 0)
            _state.Status = (byte)(0xC0 | portModes);
        else
            _state.Status = (byte)(0x80 | portModes);
        _state.FirstPeripheral = 0;

        int outputOffset = 0;
        SmpcState.PortData port1 = _state.Port1;
        SmpcState.PortData port2 = _state.Port2;
        if (port1.Size == 0 && port2.Size == 0)
        {
            port1.Size = _connections.Port1.Size;
            _connections.Port1.Data.AsSpan().CopyTo(port1.Data);
            port2.Size = _connections.Port2.Size;
            _connections.Port2.Data.AsSpan().CopyTo(port2.Data);
            _connections.FlushPort1();
            _connections.FlushPort2();
            port1.Offset = 0;
            port2.Offset = 0;
            _connections.MarkFramePolled();
        }

        Span<byte> output = _state.Output;
        if (port1.Size > 0)
        {
            if (port1.Size - port1.Offset < 32)
            {
                int remaining = port1.Size - port1.Offset;
                port1.Data.AsSpan(port1.Offset, remaining).CopyTo(output);
                outputOffset += remaining;
                port1.Size = 0;
            }
            else
            {
                port1.Data.AsSpan(0, 32).CopyTo(output);
                outputOffset += 32;
                port1.Offset += 32;
            }
        }

        if (port2.Size > 0 && outputOffset < 32)
        {
            if (port2.Size - port2.Offset < 32 - outputOffset)
            {
                port2.Data.AsSpan(port2.Offset, port2.Size - port2.Offset).CopyTo(output[outputOffset..]);
                port2.Size = 0;
            }
            else
            {
                port2.Data.AsSpan(0, 32 - outputOffset).CopyTo(output[outputOffset..]);
                port2.Offset += 32 - outputOffset;
            }
        }
    }

    private void Intback()
    {
        _state.StatusFlag = 1;
        if (_state.Intback != 0)
        {
            IntbackPeripheral();
            _connections.SendSystemManagerInterrupt();
            return;
        }

        _state.IntbackInput0 = (byte)(_state.Registers[0] & 1);
        if (_state.IntbackInput0 != 0)
        {
            _state.FirstPeripheral = 1;
            _state.Intback = (byte)((_state.Registers[1] & 8) >> 3);
            IntbackStatus();
            _state.Status = (byte)(0x4F | (_state.Intback << 5));
            _connections.SendSystemManagerInterrupt();
            return;
        }

        if ((_state.Registers[1] & 8) != 0)
        {
            _state.FirstPeripheral = 1;
            _state.Intback = 1;
            _state.Status = 0x40;
            IntbackPeripheral();
            _state.Output[31] = 0x10;
            _connections.SendSystemManagerInterrupt();
        }
    }

    public void EndIntback() => _state.Intback = 0;
}
