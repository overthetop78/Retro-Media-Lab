using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public enum PvrMachineEvent
{
    Start = (int)PvrEvent.Start,
    Pause = (int)PvrEvent.Pause,
    Resume = (int)PvrEvent.Resume,
    Terminate = (int)PvrEvent.Terminate,
    LoadState = (int)PvrEvent.LoadState,
    VBlank = (int)PvrEvent.VBlank,
    Network = (int)PvrEvent.Network,
    DiscChange = (int)PvrEvent.DiscChange,
    LocaleChange = (int)PvrEvent.LocaleChange,
}
