using RetroMediaLab.Chips.CPU.Sharp.SM51x.SM511.Services;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.PanoramaScreen.DonkeyKongCircus.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.PanoramaScreen.DonkeyKongCircus;

/// <summary>MK-96 : SM511, dalle LCD colorée et deux commandes directionnelles.</summary>
internal sealed partial class DonkeyKongCircusBoard : INintendoMachine, ISm51xPins
{
    private readonly GameAndWatchLcdDisplay _display;
    private readonly Sm511 _chip;
    private readonly short[] _audio = new short[DonkeyKongCircusConstants.SamplesPerFrame];

    internal DonkeyKongCircusBoard()
    {
        _display = new GameAndWatchLcdDisplay(DonkeyKongCircusLcdPaths.Paths, DonkeyKongCircusLcdPaths.Bindings,
            DonkeyKongCircusConstants.Width, DonkeyKongCircusConstants.Height, DonkeyKongCircusConstants.LcdBackground);
        var initialized = false;
        try { _display.PrepareBackground("Inlay");_display.PrepareLcd(); _chip = new Sm511(DonkeyKongCircusFixedProgram.Program, this); Reset(true); initialized = true; }
        finally { if (!initialized) _display.Dispose(); }
    }

    public int Width => DonkeyKongCircusConstants.Width;
    public int Height => DonkeyKongCircusConstants.Height;
    public int Pitch => Width * DonkeyKongCircusConstants.BytesPerPixel;
    public EmulationPixelFormat PixelFormat => EmulationPixelFormat.Xrgb8888;
    public float AspectRatio => DonkeyKongCircusConstants.AspectRatio;
    public double FramesPerSecond => DonkeyKongCircusConstants.FrameRate;
    public int SampleRate => DonkeyKongCircusConstants.SampleRate;
    public EmulationAudioChannelLayout AudioChannelLayout => EmulationAudioChannelLayout.Mono;
    public EmulationVideoStandard? Region => null;
    public ReadOnlyMemory<byte> Video => _display.Video;
    public ReadOnlyMemory<short> Audio => _audio;

    public void RunFrame()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_stopped) return;
        HandleButtons();
        AdvanceGame();
        RenderVideo();
    }

    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _pad = snapshot.Controllers.Count > 0 ? snapshot.Controllers[0].Buttons & 3 : 0;
        _panel = snapshot.Controllers.Count > DonkeyKongCircusConstants.OptionsGroup
            ? snapshot.Controllers[DonkeyKongCircusConstants.OptionsGroup].Buttons & 31 : 0;
    }

    public void Reset(bool cold)
    {
        _pad = _panel = _previousPanel = 0;
        ResetGame();
        _stopped = false;
        Array.Clear(_audio);
        RenderVideo();
    }

    public void Stop()
    {
        if (_stopped) return;
        try { SavePersistentClock(); }
        finally { _stopped = true; }
    }

    public void SetOption(string key, string value) => throw new ArgumentOutOfRangeException(nameof(key));

    public void SetControllerPortDevice(int port, PeripheralCategory peripheral)
    {
        if (port is < 0 or >= DonkeyKongCircusConstants.InputGroups
            || peripheral is not (PeripheralCategory.Joystick or PeripheralCategory.None))
            throw new ArgumentOutOfRangeException(nameof(port));
    }

    public void Dispose()
    {
        if (_disposed) return;
        try { Stop(); }
        finally { try { _display.Dispose(); } finally { _disposed = true; } }
    }
}
