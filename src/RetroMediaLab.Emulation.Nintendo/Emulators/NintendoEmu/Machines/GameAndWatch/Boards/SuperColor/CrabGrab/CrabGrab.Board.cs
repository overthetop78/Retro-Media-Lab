using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.SM510.Services;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.SuperColor.CrabGrab.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.SuperColor.CrabGrab;

/// <summary>UD-202 : déplacements dans quatre colonnes de crabes, une dalle LCD, commandes, horloge et état propres à l'appareil.</summary>
internal sealed partial class CrabGrabBoard : INintendoMachine, ISm51xPins
{
    private readonly GameAndWatchLcdDisplay _display;
    private readonly Sm510 _chip;
    private readonly short[] _audio = new short[CrabGrabConstants.SamplesPerFrame];

    internal CrabGrabBoard()
    {
        _display = new GameAndWatchLcdDisplay(CrabGrabLcdPaths.Paths, CrabGrabLcdPaths.Bindings,
            CrabGrabConstants.Width, CrabGrabConstants.Height, CrabGrabConstants.LcdBackground);
        var initialized = false;
        try { _display.PrepareBackground("Inlay"); _display.PrepareLcd(); _chip = new Sm510(CrabGrabFixedProgram.Program, this); Reset(true); initialized = true; }
        finally { if (!initialized) _display.Dispose(); }
    }

    public int Width => CrabGrabConstants.Width;
    public int Height => CrabGrabConstants.Height;
    public int Pitch => Width * CrabGrabConstants.BytesPerPixel;
    public EmulationPixelFormat PixelFormat => EmulationPixelFormat.Xrgb8888;
    public float AspectRatio => CrabGrabConstants.AspectRatio;
    public double FramesPerSecond => CrabGrabConstants.FrameRate;
    public int SampleRate => CrabGrabConstants.SampleRate;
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
        _pad = snapshot.Controllers.Count > 0 ? snapshot.Controllers[0].Buttons & 15 : 0;
        _panel = snapshot.Controllers.Count > CrabGrabConstants.OptionsGroup
            ? snapshot.Controllers[CrabGrabConstants.OptionsGroup].Buttons & 31 : 0;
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
        if (port is < 0 or >= CrabGrabConstants.InputGroups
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
