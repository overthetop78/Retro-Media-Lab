using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.SM510.Services;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenHorizontal.MarioBros.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenHorizontal.MarioBros;

/// <summary>MW-56 : caisses, convoyeurs et chargement des camions, deux dalles LCD, commandes, horloge et état propres à l'appareil.</summary>
internal sealed partial class MarioBrosBoard : INintendoMachine, ISm51xPins
{
    private readonly GameAndWatchLcdDisplay _display;
    private readonly Sm510 _chip;
    private readonly short[] _audio = new short[MarioBrosConstants.SamplesPerFrame];

    internal MarioBrosBoard()
    {
        _display = new GameAndWatchLcdDisplay(MarioBrosLcdPaths.Paths, MarioBrosLcdPaths.Bindings,
            MarioBrosConstants.Width, MarioBrosConstants.Height,
            MarioBrosConstants.LcdNativeWidth, MarioBrosConstants.LcdNativeHeight, MarioBrosConstants.LcdBackground);
        var initialized = false;
        try { _chip = new Sm510(MarioBrosFixedProgram.Program, this); Reset(true); initialized = true; }
        finally { if (!initialized) _display.Dispose(); }
    }

    public int Width => MarioBrosConstants.Width;
    public int Height => MarioBrosConstants.Height;
    public int Pitch => Width * MarioBrosConstants.BytesPerPixel;
    public EmulationPixelFormat PixelFormat => EmulationPixelFormat.Xrgb8888;
    public float AspectRatio => (float)Width / Height;
    public double FramesPerSecond => MarioBrosConstants.FrameRate;
    public int SampleRate => MarioBrosConstants.SampleRate;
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
        _panel = snapshot.Controllers.Count > MarioBrosConstants.OptionsGroup
            ? snapshot.Controllers[MarioBrosConstants.OptionsGroup].Buttons & 31 : 0;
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
        if (port is < 0 or >= MarioBrosConstants.InputGroups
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
