namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKong.Constants;
internal static class DonkeyKongConstants
{
    internal const string Model = ModelConstants.GameWatchDonkeyKong, Prefix = "nintendoemu.game-watch.donkey-kong.";
    internal const int Width = 1084, Height = 1440, FrameRate = 60, SampleRate = 44100;
    internal const int SamplesPerFrame = SampleRate / FrameRate, BytesPerPixel = 4, InputGroups = 2, OptionsGroup = 1;
    internal const int LcdNativeWidth = 1024, LcdNativeHeight = 1360, FramePhaseUnit = 1000;
    internal const uint LcdBackground = 0xff262727;
    internal const int MovePhase = 6600, CraneStepPhase = 27000, AwardStepPhase = 5700;
    internal const short SpeakerLevel = 8192;
    internal const string Left = "Left", Right = "Right", Up = "Up", Down = "Down", Jump = "Jump", GameA = "GameA", GameB = "GameB", Time = "Time", Reset = "Reset", Alarm = "Alarm";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchDonkeyKongControls, OptionsVisual = PeripheralHardwareIds.NintendoGameWatchDonkeyKongOptions;
}
