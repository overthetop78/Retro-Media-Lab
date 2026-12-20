using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void BindHardwareEvents() => DreamcastEvents.BindMachine(HandleHardwareEvent);

    private void UnbindHardwareEvents() => DreamcastEvents.UnbindMachine(HandleHardwareEvent);

    private void HandleHardwareEvent(DreamcastEvent kind)
    {
        switch (kind)
        {
            case DreamcastEvent.Start:
                MapleMachine.NotifyStart();
                break;
            case DreamcastEvent.Terminate:
                MapleMachine.NotifyTerminate();
                DreamcastAudioOutput.Reset();
                break;
            case DreamcastEvent.LoadState:
                MapleMachine.NotifyLoadState();
                break;
        }
        Holly?.GraphicsBroadcast((PvrMachineEvent)kind);
    }
}
