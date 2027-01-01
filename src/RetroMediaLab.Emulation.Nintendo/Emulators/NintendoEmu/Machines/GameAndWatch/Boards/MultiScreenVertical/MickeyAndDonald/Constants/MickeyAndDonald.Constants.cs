namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.MickeyAndDonald.Constants;
internal static class MickeyAndDonaldConstants
{
    internal const string Model = ModelConstants.GameWatchMickeyAndDonald;
    internal const string Prefix = "nintendoemu.game-watch.mickey-and-donald.";
    internal const int Width=640, Height=415, FrameRate=60, SampleRate=44100;
    internal const float AspectRatio = 54f / 35f;
    internal const int OutputWidth = Width, OutputHeight = Height * 2 + 20;
    internal const float OutputAspectRatio = (float)OutputWidth / OutputHeight;
    internal const int SamplesPerFrame=735, BytesPerPixel=4, InputGroups=2, OptionsGroup=1;
    internal const uint LcdBackground=0xff262727;
    internal const short SpeakerLevel=8192;
    internal const string Left="Left",Right="Right",Up="Up",Down="Down",Time="Time",GameA="GameA",GameB="GameB",Reset="Reset",Alarm="Alarm";
    internal const string ControlsVisual=PeripheralHardwareIds.NintendoGameWatchMickeyAndDonaldControls,OptionsVisual=PeripheralHardwareIds.NintendoGameWatchMickeyAndDonaldOptions;
}
