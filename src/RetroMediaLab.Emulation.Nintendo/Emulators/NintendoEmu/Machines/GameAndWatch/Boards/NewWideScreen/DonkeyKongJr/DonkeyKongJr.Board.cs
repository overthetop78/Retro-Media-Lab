using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.SM510.Services;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.DonkeyKongJr.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.DonkeyKongJr;

/// <summary>DJ-101 : saut, lianes et obstacles, une dalle LCD, commandes, horloge et état propres à l'appareil.</summary>
internal sealed partial class DonkeyKongJrBoard : INintendoMachine, ISm51xPins
{
    private readonly GameAndWatchLcdDisplay _display;
    private readonly Sm510 _chip;
    private readonly short[] _audio = new short[DonkeyKongJrConstants.SamplesPerFrame];

    internal DonkeyKongJrBoard()
    {
        _display = new GameAndWatchLcdDisplay(DonkeyKongJrLcdPaths.Paths, DonkeyKongJrLcdPaths.Bindings,
            DonkeyKongJrConstants.Width, DonkeyKongJrConstants.Height,
            DonkeyKongJrConstants.LcdNativeWidth, DonkeyKongJrConstants.LcdNativeHeight, DonkeyKongJrConstants.LcdBackground);
        var initialized = false;
        try { _chip = new Sm510(DonkeyKongJrFixedProgram.Program, this); Reset(true); initialized = true; }
        finally { if (!initialized) _display.Dispose(); }
    }

    public int Width => DonkeyKongJrConstants.Width;
    public int Height => DonkeyKongJrConstants.Height;
    public int Pitch => Width * DonkeyKongJrConstants.BytesPerPixel;
    public EmulationPixelFormat PixelFormat => EmulationPixelFormat.Xrgb8888;
    public float AspectRatio => (float)Width / Height;
    public double FramesPerSecond => DonkeyKongJrConstants.FrameRate;
    public int SampleRate => DonkeyKongJrConstants.SampleRate;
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
        _pad = snapshot.Controllers.Count > 0 ? snapshot.Controllers[0].Buttons & 31 : 0;
        _panel = snapshot.Controllers.Count > DonkeyKongJrConstants.OptionsGroup
            ? snapshot.Controllers[DonkeyKongJrConstants.OptionsGroup].Buttons & 31 : 0;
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
        if (port is < 0 or >= DonkeyKongJrConstants.InputGroups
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
