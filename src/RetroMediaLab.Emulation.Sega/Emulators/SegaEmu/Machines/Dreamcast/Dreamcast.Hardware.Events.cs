using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void BindHardwareEvents() => Events.BindMachine(HandleHardwareEvent);

    private void UnbindHardwareEvents() => Events.UnbindMachine(HandleHardwareEvent);

    private void HandleHardwareEvent(DreamcastEvent kind)
    {
        switch (kind)
        {
            case DreamcastEvent.Start:
                Maple.NotifyStart();
                break;
            case DreamcastEvent.Terminate:
                Maple.NotifyTerminate();
                AudioOutput.Reset();
                break;
            case DreamcastEvent.LoadState:
                Maple.NotifyLoadState();
                break;
        }
        Holly?.GraphicsBroadcast((PvrMachineEvent)kind);
    }
}
