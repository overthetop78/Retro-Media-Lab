using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private void SetDreamcastLightGunPosition(int port, EmulationControllerState state, EmulationPointerState pointer)
    {
        if (pointer.DeltaX != 0 || pointer.DeltaY != 0)
            _pointingUsesMouse[port] = true;
        else if (state.LeftX != 0 || state.LeftY != 0)
            _pointingUsesMouse[port] = false;
        if (_pointingUsesMouse[port])
        {
            int sensitivity = PointerConstants.Percent(_configuration?.Options?.GetValueOrDefault(PointerConstants.SpeedKey) ?? string.Empty,
                DreamcastLightGunConstants.DefaultSensitivity);
            _pointerX[port] = MoveAbsolutePointer(_pointerX[port], pointer.DeltaX, sensitivity, ref _absoluteRemainderX[port]);
            _pointerY[port] = MoveAbsolutePointer(_pointerY[port], pointer.DeltaY, sensitivity, ref _absoluteRemainderY[port]);
        }
        int x = _pointingUsesMouse[port] ? _pointerX[port] : state.LeftX;
        int y = _pointingUsesMouse[port] ? _pointerY[port] : state.LeftY;
        MapleMachine.SetAbsolutePointer(port,
            (x + DreamcastLightGunConstants.AxisMaximum) * (DreamcastLightGunConstants.Width - 1) / DreamcastLightGunConstants.AxisSpan,
            (y + DreamcastLightGunConstants.AxisMaximum) * (DreamcastLightGunConstants.Height - 1) / DreamcastLightGunConstants.AxisSpan);
    }
}
