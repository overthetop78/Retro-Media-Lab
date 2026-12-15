namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    private void StartSound()
    {
        _state.SoundReset = 1;
        _bus.SetSoundCpuRunning(true);
    }

    private void StopSound()
    {
        _state.SoundReset = 0;
        _bus.SetSoundCpuRunning(false);
    }

    public void SetResetButton(bool pressed)
    {
        _state.ResetButton = (byte)(pressed ? 1 : 0);
        _state.ResetButtonPulse = false;
    }

    public void ResetButton()
    {
        SetResetButton(true);
        _state.ResetButtonPulse = true;
    }

    private void UpdateResetButton()
    {
        if (_state.ResetButton == 0)
        {
            _state.ResetButtonFrames = 0;
            _state.ResetButtonNmiSent = false;
            return;
        }
        if (_state.ResetButtonFrames < ResetDebounceFrames)
            _state.ResetButtonFrames++;
        if (_state.ResetButtonFrames == ResetDebounceFrames
            && !_state.ResetButtonNmiSent && _state.ResetDisabled == 0)
        {
            _state.ResetButtonNmiSent = true;
            _bus.RequestMasterNmi();
        }
        if (_state.ResetButtonPulse && _state.ResetButtonFrames == ResetDebounceFrames)
            _state.ResetButton = 0;
    }

    private void EnableReset()
    {
        _state.ResetDisabled = 0;
    }

    private void DisableReset()
    {
        _state.ResetDisabled = 1;
    }
}
