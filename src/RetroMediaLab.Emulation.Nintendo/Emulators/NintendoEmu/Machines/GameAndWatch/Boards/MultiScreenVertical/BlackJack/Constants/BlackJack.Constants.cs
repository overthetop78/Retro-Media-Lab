namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BlackJack.Constants;

internal static class BlackJackConstants
{
    internal const string Model = ModelConstants.GameWatchBlackJack;
    internal const string Prefix = "nintendoemu.game-watch.black-jack.";
    internal const int Width = 960, Height = 1341, BytesPerPixel = 4;
    internal const int LcdNativeWidth = Width, LcdNativeHeight = Height;
    internal const int TopHeight = 645, BottomY = 693, BottomHeight = 648;
    internal const uint LcdBackground = 0xff262727;
    internal const int OscillatorHz = 32768, DividerTickHz = OscillatorHz / 2048;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumWallet = 9999, MaximumBet = 100;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchBlackJackControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchBlackJackOptions;
    internal const short SpeakerLevel = 8192;
    internal const string DoubleDown = "DoubleDown", Hit = "Hit", Stand = "Stand", Enter = "Enter";
    internal const string Time = "Time", GameA = "GameA", GameB = "GameB", Alarm = "Alarm", Reset = "Reset";
}
