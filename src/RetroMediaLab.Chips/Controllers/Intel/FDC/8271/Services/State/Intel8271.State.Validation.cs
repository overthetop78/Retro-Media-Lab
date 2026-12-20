using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Contracts;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private void ValidateStateValues(Intel8271State state)
    {
        if ((uint)state.Drive >= Intel8271Constants.DriveCount ||
            (uint)state.ParameterCount > Intel8271Constants.ParameterCapacity ||
            state.RequiredParameters < -1 || state.RequiredParameters > Intel8271Constants.ParameterCapacity ||
            state.InputClockCount < 0 || state.MechanicalSpeedPercent < 0 ||
            state.Offset < 0 || state.SerialPayloadOffset < 0 || state.SerialFieldOffset < 0 || state.WriteFieldOffset < 0 ||
            (uint)state.WriteHalfBit > Intel8271Constants.FmBitsPerWord || state.WriteHalfDelay < 0 ||
            state.WriteFraction < 0 || state.SerialFraction < 0 || state.ReadPulseGap < 0 ||
            state.RegisterClockFraction < 0 || state.StepTicks < 0 || state.SettleTicks < 0 || state.LoadTicks < 0 ||
            state.WritePulseAge < -1 || state.DataRequest != state.AwaitingData)
            throw new ArgumentException("Invalid Intel 8271 state.", nameof(state));

        if (state.RegisterClockFraction % _clockGcd != 0 || state.SerialFraction % _clockGcd != 0 ||
            state.WriteFraction % _clockGcd != 0 || state.ReadPulseGap % _clockGcd != 0 ||
            (_ownerClockRatio == 1 && _chipClockRatio == 1 && state.RegisterClockFraction != 0))
            throw new ArgumentException("Invalid clock fraction in Intel 8271 state.", nameof(state));
        foreach (var track in state.PhysicalTracks)
            if ((uint)track > byte.MaxValue)
                throw new ArgumentException("Invalid physical track.", nameof(state));
    }
}
