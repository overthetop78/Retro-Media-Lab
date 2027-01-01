namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.PanoramaScreen.DonkeyKongJr.Constants;

internal static class DonkeyKongJrConstants
{
    internal const string Model = ModelConstants.GameWatchDonkeyKongJrPanoramaScreen;
    internal const string Prefix = "nintendoemu.game-watch.donkey-kong-jr-panorama-screen.";
    internal const int Width = 800, Height = 412, BytesPerPixel = 4;
    internal const float AspectRatio = 68f / 35f;
    internal const uint LcdBackground = 0xff000000;
    internal const int OscillatorHz = 32768;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumScore = 999, InputGroups = 2, OptionsGroup = 1;
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchDonkeyKongJrPanoramaScreenControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchDonkeyKongJrPanoramaScreenOptions;
    internal const string Left = "Left", Right = "Right", Up = "Up", Down = "Down", Jump = "Jump";
    internal const string Time = "Time", GameA = "GameA", GameB = "GameB", Alarm = "Alarm", Reset = "Reset";
}
