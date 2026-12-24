namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

// Command 0x09 values, manual V1.6 section 3.4.3.
public enum Yx5200MediaDevice : byte
{
    Usb = 1,
    Sd = 2,
    Auxiliary = 3,
    Flash = 4,
    Pc = 5,
    Sleep = 6
}
