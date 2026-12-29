using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame;

internal sealed partial class ComputerTvGameBoard : INintendoMachine
{
    int INintendoMachine.Width => _video.Width;
    int INintendoMachine.Height => _video.Height;
    int INintendoMachine.Pitch => _video.Width * ComputerTvGameBoardConstants.BytesPerPixel;
    EmulationPixelFormat INintendoMachine.PixelFormat => EmulationPixelFormat.Xrgb8888;
    float INintendoMachine.AspectRatio => ComputerTvGameBoardConstants.AspectRatio;
    double INintendoMachine.FramesPerSecond => ComputerTvGameBoardConstants.FrameRate;
    int INintendoMachine.SampleRate => ComputerTvGameBoardConstants.SampleRate;
    EmulationAudioChannelLayout INintendoMachine.AudioChannelLayout => EmulationAudioChannelLayout.Mono;
    EmulationVideoStandard? INintendoMachine.Region => EmulationVideoStandard.Ntsc;
    ReadOnlyMemory<byte> INintendoMachine.Video => Video;
    ReadOnlyMemory<short> INintendoMachine.Audio => Audio;
    void INintendoMachine.RunFrame() => RunFrame();
    void INintendoMachine.Reset(bool cold) => Reset(cold);
    void INintendoMachine.Stop() => _stopped = true;
    void INintendoMachine.SetOption(string key, string value) => throw new ArgumentOutOfRangeException(nameof(key));
    void INintendoMachine.SetControllerPortDevice(int port, PeripheralCategory peripheral)
    {
        if (port is < 0 or >= ComputerTvGameConfigurationConstants.InputGroupCount || peripheral is not (PeripheralCategory.Joystick or PeripheralCategory.None))
            throw new ArgumentOutOfRangeException(nameof(port));
    }
    void INintendoMachine.SetInput(EmulationInputSnapshot snapshot)
    {
        uint pressed = 0;
        for (var port = 0; port < Math.Min(snapshot.Controllers.Count, ComputerTvGameConfigurationConstants.InputGroupCount); port++)
            pressed |= snapshot.Controllers[port].Buttons;
        SetInput((byte)~pressed);
    }
    public void Dispose() => _stopped = true;
}
