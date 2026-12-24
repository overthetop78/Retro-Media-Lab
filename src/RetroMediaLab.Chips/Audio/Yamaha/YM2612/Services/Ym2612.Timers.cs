
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void AdvanceTimerA()
    {
        unchecked
        {
            if (((_state.OPN.Control.mode & TimerALoadMask) != 0))
            {
                _state.OPN.Control.TAC--;
                if ((_state.OPN.Control.TAC <= 0))
                {
                    if (((_state.OPN.Control.mode & TimerAStatusEnableMask) != 0)) _state.OPN.Control.status |= TimerAStatusFlag;
                    _state.OPN.Control.TAC = _state.OPN.Control.TAL;
                    if (((_state.OPN.Control.mode & SpecialChannelModeMask) == CsmModeValue)) TriggerCsmKeyOn();
                }
            }
        }
    }
    private void AdvanceTimerB(int samples)
    {
        unchecked
        {
            if (((_state.OPN.Control.mode & TimerBLoadMask) != 0))
            {
                _state.OPN.Control.TBC -= samples;
                if ((_state.OPN.Control.TBC <= 0))
                {
                    if (((_state.OPN.Control.mode & TimerBStatusEnableMask) != 0)) _state.OPN.Control.status |= TimerBStatusFlag;
                    do
                    {
                        _state.OPN.Control.TBC += _state.OPN.Control.TBL;
                    } while ((_state.OPN.Control.TBC <= 0));
                }
            }
        }
    }
    private void WriteTimerControl(int value)
    {
        unchecked
        {
            if ((((_state.OPN.Control.mode ^ unchecked((uint)(value))) & SpecialChannelModeMask) != 0))
            {
                _state.CH[SpecialChannelIndex].Operators[(int)(0)].Incr = InvalidPhaseIncrement;
                if ((((value & (int)SpecialChannelModeMask) != (int)CsmModeValue) && (_state.OPN.SL3.key_csm != 0)))
                {
                    KeyOffCsm(_state.CH[SpecialChannelIndex], 0);
                    KeyOffCsm(_state.CH[SpecialChannelIndex], 2);
                    KeyOffCsm(_state.CH[SpecialChannelIndex], 1);
                    KeyOffCsm(_state.CH[SpecialChannelIndex], 3);
                    _state.OPN.SL3.key_csm = unchecked((byte)(0));
                }
            }
            if ((((value & (int)TimerALoadMask) != 0) && (!((_state.OPN.Control.mode & TimerALoadMask) != 0)))) _state.OPN.Control.TAC = _state.OPN.Control.TAL;
            if ((((value & (int)TimerBLoadMask) != 0) && (!((_state.OPN.Control.mode & TimerBLoadMask) != 0)))) _state.OPN.Control.TBC = _state.OPN.Control.TBL;
            _state.OPN.Control.status &= unchecked((byte)(((~value) >> StatusResetShift)));
            _state.OPN.Control.mode = unchecked((uint)(value));
        }
    }
}
