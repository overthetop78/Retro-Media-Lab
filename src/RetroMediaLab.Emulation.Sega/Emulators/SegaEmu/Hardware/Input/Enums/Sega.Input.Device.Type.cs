namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal enum SegaInputDeviceType : byte
{
    Pad3Buttons = 0,
    Pad6Buttons = 1,
    Pad2Buttons = 2,
    Mouse = 3,
    LightGun = 4,
    Paddle = 5,
    SportsPad = 6,
    GraphicBoard = 7,
    Pico = 8,
    TerebiOekaki = 9,
    Xe1Ap = 10,
    Activator = 11,
    Smash = 12,
    None = byte.MaxValue
}
