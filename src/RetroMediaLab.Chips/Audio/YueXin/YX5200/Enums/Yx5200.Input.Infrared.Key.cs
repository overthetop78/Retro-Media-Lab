namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

// Logical buttons; these values are not physical IR command codes.
public enum Yx5200InfraredKey : byte
{
    Digit0, Digit1, Digit2, Digit3, Digit4, Digit5, Digit6, Digit7, Digit8, Digit9,
    ToggleInterruptMode, CycleDevice, RepeatAll, Previous, Next, PlayPause,
    VolumeDown, VolumeUp, Equalizer, Sleep, Confirm
}
