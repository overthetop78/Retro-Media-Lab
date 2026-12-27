namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    private void SetSoundRunning(bool running)
    {
        _state.SoundReset = (byte)(running ? 1 : 0);
        _bus.SetSoundCpuRunning(running);
    }
}
