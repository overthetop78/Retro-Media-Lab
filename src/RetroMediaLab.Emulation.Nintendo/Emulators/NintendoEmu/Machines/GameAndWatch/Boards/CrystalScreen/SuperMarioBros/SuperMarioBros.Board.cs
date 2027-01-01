using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.SM511.Services;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.CrystalScreen.SuperMarioBros.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.CrystalScreen.SuperMarioBros;

/// <summary>YM-801 (programme local YM-105) : mondes, déplacements et saut, une dalle LCD, commandes, horloge et état propres à l'appareil.</summary>
internal sealed partial class SuperMarioBrosBoard : INintendoMachine, ISm51xPins
{
    private readonly GameAndWatchLcdDisplay _display;
    private readonly Sm511 _chip;
    private readonly short[] _audio = new short[SuperMarioBrosConstants.SamplesPerFrame];

    internal SuperMarioBrosBoard()
    {
        _display = new GameAndWatchLcdDisplay(SuperMarioBrosLcdPaths.Paths, SuperMarioBrosLcdPaths.Bindings,
            SuperMarioBrosConstants.Width, SuperMarioBrosConstants.Height, SuperMarioBrosConstants.LcdBackground);
        var initialized = false;
        try { _display.PrepareBackground("Inlay");_display.PrepareLcd(); _chip = new Sm511(SuperMarioBrosFixedProgram.Program, this); Reset(true); initialized = true; }
        finally { if (!initialized) _display.Dispose(); }
    }

    public int Width => SuperMarioBrosConstants.Width;
    public int Height => SuperMarioBrosConstants.Height;
    public int Pitch => Width * SuperMarioBrosConstants.BytesPerPixel;
    public EmulationPixelFormat PixelFormat => EmulationPixelFormat.Xrgb8888;
    public float AspectRatio => SuperMarioBrosConstants.AspectRatio;
    public double FramesPerSecond => SuperMarioBrosConstants.FrameRate;
    public int SampleRate => SuperMarioBrosConstants.SampleRate;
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
        _panel = snapshot.Controllers.Count > SuperMarioBrosConstants.OptionsGroup
            ? snapshot.Controllers[SuperMarioBrosConstants.OptionsGroup].Buttons & 15 : 0;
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
        if (port is < 0 or >= SuperMarioBrosConstants.InputGroups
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
