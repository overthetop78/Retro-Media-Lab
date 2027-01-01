using RetroMediaLab.Chips.CPU.Sharp.SM51x.SM511.Services;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MicroVsSystem.DonkeyKong3.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MicroVsSystem.DonkeyKong3;

/// <summary>AK-302 : deux manettes, dalle LCD, SM511 et horloge propres.</summary>
internal sealed partial class DonkeyKong3Board : INintendoMachine, ISm51xPins
{
    private readonly GameAndWatchLcdDisplay _display;
    private readonly Sm511 _chip;
    private readonly short[] _audio = new short[DonkeyKong3Constants.SamplesPerFrame];

    internal DonkeyKong3Board()
    {
        _display = new GameAndWatchLcdDisplay(DonkeyKong3LcdPaths.Paths, DonkeyKong3LcdPaths.Bindings,
            DonkeyKong3Constants.Width, DonkeyKong3Constants.Height, DonkeyKong3Constants.LcdBackground);
        var initialized = false;
        try { _display.PrepareBackground("Inlay");_display.PrepareLcd(); _chip = new Sm511(DonkeyKong3FixedProgram.Program, this); Reset(true); initialized = true; }
        finally { if (!initialized) _display.Dispose(); }
    }

    public int Width => DonkeyKong3Constants.Width;
    public int Height => DonkeyKong3Constants.Height;
    public int Pitch => Width * DonkeyKong3Constants.BytesPerPixel;
    public EmulationPixelFormat PixelFormat => EmulationPixelFormat.Xrgb8888;
    public float AspectRatio => DonkeyKong3Constants.AspectRatio;
    public double FramesPerSecond => DonkeyKong3Constants.FrameRate;
    public int SampleRate => DonkeyKong3Constants.SampleRate;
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
        _panel = snapshot.Controllers.Count > DonkeyKong3Constants.OptionsGroup
            ? snapshot.Controllers[DonkeyKong3Constants.OptionsGroup].Buttons & 31 : 0;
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
        if (port is < 0 or >= DonkeyKong3Constants.InputGroups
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
