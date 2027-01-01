namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.TableTop.DonkeyKongJr.Constants;

internal static class DonkeyKongJrConstants
{
    internal const string Model = ModelConstants.GameWatchDonkeyKongJrTableTop;
    internal const string Prefix = "nintendoemu.game-watch.donkey-kong-jr-table-top.";
    internal const int Width = 800, Height = 602, BytesPerPixel = 4;
    internal const float AspectRatio = 93f / 70f;
    internal const uint LcdBackground = 0xff000000;
    internal const int OscillatorHz = 32768;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumScore = 999, InputGroups = 2, OptionsGroup = 1;
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchDonkeyKongJrTableTopControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchDonkeyKongJrTableTopOptions;
    internal const string Left = "Left", Right = "Right", Up = "Up", Down = "Down", Jump = "Jump";
    internal const string Time = "Time", GameA = "GameA", GameB = "GameB", Alarm = "Alarm", Reset = "Reset";
}
