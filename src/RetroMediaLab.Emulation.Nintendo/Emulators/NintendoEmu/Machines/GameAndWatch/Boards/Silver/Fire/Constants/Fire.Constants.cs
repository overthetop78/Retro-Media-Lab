namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire.Constants;

internal static class FireConstants
{
    internal const string Model = ModelConstants.GameWatchFire, Prefix = "nintendoemu.game-watch.fire.";
    internal const string ResourcePrefix = "Emulation.Nintendo.GameAndWatch.Fire.";
    internal const int Width = 640, Height = 400, FrameRate = 60, SampleRate = 44100;
    internal const float AspectRatio = 8f / 5f;
    internal const int SamplesPerFrame = SampleRate / FrameRate, BytesPerPixel = 4;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const short SpeakerLevel = 8192;
    internal const string Left = "Left", Right = "Right", GameA = "GameA", GameB = "GameB", Time = "Time", Reset = "Reset";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchFireControls, OptionsVisual = PeripheralHardwareIds.NintendoGameWatchFireOptions;
}
