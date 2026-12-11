

namespace RetroMediaLab.Chips.Controllers.Sega.SMPC;


public sealed partial class Smpc
{

    public void Execute(int microseconds, int line)
    {
        if (_state.RtcValid)
        {
            _state.RtcMicroseconds += microseconds;
            while (_state.RtcMicroseconds >= 1_000_000)
            {
                IncrementRtcTime();
                _state.RtcMicroseconds -= 1_000_000;
            }
        }

        if (_state.Timing > 0)
        {
            if (_intbackWaitForLine && line == 207)
            {
                _state.Timing = -1;
                _intbackWaitForLine = false;
            }

            _state.Timing -= microseconds;
            if (_state.Timing <= 0)
            {
                byte command = _state.Command;
                switch (command)
                {
                    case 0x02: _connections.StartSlave(); break;
                    case 0x03: _connections.StopSlave(); break;
                    case 0x06: StartSound(); break;
                    case 0x07: StopSound(); break;
                    case 0x0E: ChangeClock352(); break;
                    case 0x0F: ChangeClock320(); break;
                    case 0x10: Intback(); break;
                    case 0x16:
                        if (!_state.RtcSetAwaitingCommit)
                        {
                            _state.Output[31] = 0x16;
                            _state.RtcSetAwaitingCommit = true;
                            _state.Timing += 95; // 380 SMPC clocks at 4 MHz.
                            if (_state.Timing > 0)
                                return;
                        }
                        _state.RtcSetAwaitingCommit = false;
                        SetTime();
                        break;
                    case 0x17: SetSmem(); break;
                    case 0x18: RequestNmi(); break;
                    case 0x19: EnableReset(); break;
                    case 0x1A: DisableReset(); break;
                }
                _state.StatusFlag = 0;
            }
        }
    }

    private void SetTiming()
    {
        switch (_state.Command)
        {
            case 0:
            case 0x08:
            case 0x09:
            case 0x0D:
            case 0x0E:
            case 0x0F:
                _state.Timing = 1;
                return;
            case 0x10:
                if (_state.Intback != 0)
                {
                    _state.Timing = 16000;
                    _intbackWaitForLine = true;
                }
                else
                {
                    if (_state.Registers[0] == 0x01 && (_state.Registers[1] & 8) != 0)
                        _state.Timing = 250;
                    else if (_state.Registers[0] == 0x01 && (_state.Registers[1] & 8) == 0)
                        _state.Timing = 250;
                    else if (_state.Registers[0] == 0 && (_state.Registers[1] & 8) != 0)
                    {
                        _state.Timing = 16000;
                        _intbackWaitForLine = true;
                    }
                }
                return;
            case 0x16:
                _state.RtcSetAwaitingCommit = false;
                _state.Timing = 23; // 92 SMPC clocks at 4 MHz.
                return;
            case 0x17:
            case 0x02:
            case 0x03:
            case 0x06:
            case 0x07:
            case 0x18:
            case 0x19:
            case 0x1A:
                _state.Timing = 1;
                return;
            default:
                _state.StatusFlag = 0;
                break;
        }
    }
}
