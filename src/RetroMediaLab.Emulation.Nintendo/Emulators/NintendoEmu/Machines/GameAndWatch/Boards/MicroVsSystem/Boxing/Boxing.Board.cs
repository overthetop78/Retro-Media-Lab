using RetroMediaLab.Chips.CPU.Sharp.SM51x.SM511.Services;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MicroVsSystem.Boxing.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MicroVsSystem.Boxing;

/// <summary>BX-301 : deux manettes, dalle LCD, SM511 et horloge propres.</summary>
internal sealed partial class BoxingBoard : INintendoMachine, ISm51xPins
{
    private readonly GameAndWatchLcdDisplay _display;
    private readonly Sm511 _chip;
    private readonly short[] _audio = new short[BoxingConstants.SamplesPerFrame];

    internal BoxingBoard()
    {
        _display = new GameAndWatchLcdDisplay(BoxingLcdPaths.Paths, BoxingLcdPaths.Bindings,
            BoxingConstants.Width, BoxingConstants.Height, BoxingConstants.LcdBackground);
        var initialized = false;
        try { _display.PrepareBackground("Inlay");_display.PrepareLcd(); _chip = new Sm511(BoxingFixedProgram.Program, this); Reset(true); initialized = true; }
        finally { if (!initialized) _display.Dispose(); }
    }

    public int Width => BoxingConstants.Width;
    public int Height => BoxingConstants.Height;
    public int Pitch => Width * BoxingConstants.BytesPerPixel;
    public EmulationPixelFormat PixelFormat => EmulationPixelFormat.Xrgb8888;
    public float AspectRatio => BoxingConstants.AspectRatio;
    public double FramesPerSecond => BoxingConstants.FrameRate;
    public int SampleRate => BoxingConstants.SampleRate;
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
        _pad2 = snapshot.Controllers.Count > 1 ? snapshot.Controllers[1].Buttons & 31 : 0;
        _panel = snapshot.Controllers.Count > BoxingConstants.OptionsGroup
            ? snapshot.Controllers[BoxingConstants.OptionsGroup].Buttons & 31 : 0;
    }

    public void Reset(bool cold)
    {
        _pad = _pad2 = _panel = _previousPanel = 0;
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
        if (port is < 0 or >= BoxingConstants.InputGroups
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
