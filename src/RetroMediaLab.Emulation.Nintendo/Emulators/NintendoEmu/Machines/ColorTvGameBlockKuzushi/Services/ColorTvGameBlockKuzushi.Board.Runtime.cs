using System.Globalization;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Enums;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Functions;
using BoardConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants.BlockKuzushiBoardConstants;
using Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants.BlockKuzushiConfigurationConstants;
using Inputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants.BlockKuzushiInputConstants;
using MitsubishiChip = RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Services.M58821P;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi;

internal sealed partial class ColorTvGameBlockKuzushiBoard : INintendoMachine
{
    private readonly Dictionary<string, string> _runtimeOptions = new(StringComparer.Ordinal);
    private EmulationInputSnapshot _input = EmulationInputSnapshot.Empty;
    private uint _previousOptions;
    private short _paddle;
    private bool _resetPulse, _stopped;
    internal ColorTvGameBlockKuzushiBoard(IReadOnlyDictionary<string, string>? options = null)
    {
        foreach (var option in BlockKuzushiConfiguration.Defaults) _runtimeOptions[option.Key] = option.Value;
        foreach (var option in options ?? new Dictionary<string, string>()) _runtimeOptions[option.Key] = option.Value;
        var settings = BlockKuzushiConfiguration.Read(_runtimeOptions);
        _chip.SetInput(new(settings.Game, settings.Balls, 0, false, false));
    }
    int INintendoMachine.Width => Width;
    int INintendoMachine.Height => Height;
    int INintendoMachine.Pitch => Width * BoardConstants.BytesPerPixel;
    EmulationPixelFormat INintendoMachine.PixelFormat => EmulationPixelFormat.Xrgb8888;
    float INintendoMachine.AspectRatio => BoardConstants.AspectRatio;
    double INintendoMachine.FramesPerSecond => MitsubishiChip.NominalFrameRate;
    int INintendoMachine.SampleRate => MitsubishiChip.NominalSampleRate;
    EmulationAudioChannelLayout INintendoMachine.AudioChannelLayout => EmulationAudioChannelLayout.Mono;
    EmulationVideoStandard? INintendoMachine.Region => EmulationVideoStandard.Ntsc;
    ReadOnlyMemory<byte> INintendoMachine.Video => Video;
    ReadOnlyMemory<short> INintendoMachine.Audio => Audio;
    bool INintendoMachine.SupportsPointerCapture => true;
    IReadOnlyList<CoreOption> INintendoMachine.Options => BlockKuzushiConfiguration.RuntimeOptions(_runtimeOptions);
    void INintendoMachine.RunFrame()
    {
        if (_stopped) return;
        var driver = Controller(0); var panel = Controller(Settings.OptionsGroup);
        var rising = panel.Buttons & ~_previousOptions; _previousOptions = panel.Buttons;
        var settings = BlockKuzushiConfiguration.Read(_runtimeOptions);
        if ((rising & (1u << Inputs.Buttons[Inputs.NextGame])) != 0)
            _runtimeOptions[Settings.Game] = ((M58821PGame)(((int)settings.Game + 1) % 6)).ToString();
        if ((rising & (1u << Inputs.Buttons[Inputs.NextBalls])) != 0)
            _runtimeOptions[Settings.Balls] = (settings.Balls == 7 ? 3 : settings.Balls + 2).ToString(CultureInfo.InvariantCulture);
        if (driver.Controls.ContainsKey(Inputs.AnalogAxis)) _paddle = driver.LeftY;
        else
        {
            var direction = (Pressed(driver, Inputs.Down) ? 1 : 0) - (Pressed(driver, Inputs.Up) ? 1 : 0);
            var delta = _input.Pointers.Count > 0 ? _input.Pointers[0].DeltaX : _input.Pointer.DeltaX;
            _paddle = (short)Math.Clamp(_paddle + direction * BoardConstants.PaddleStep + (long)delta * BoardConstants.PointerStep, short.MinValue, short.MaxValue);
        }
        settings = BlockKuzushiConfiguration.Read(_runtimeOptions);
        SetInput(new(settings.Game, settings.Balls, _paddle, Pressed(driver, Inputs.Serve), _resetPulse || Pressed(panel, Inputs.Reset)));
        RunFrame(); _resetPulse = false;
        _input = _input with { Pointer = _input.Pointer with { DeltaX = 0, DeltaY = 0 }, Pointers = [] };
    }
    private EmulationControllerState Controller(int port) => port < _input.Controllers.Count ? _input.Controllers[port] : EmulationControllerState.Empty;
    private static bool Pressed(EmulationControllerState controller, string command) => (controller.Buttons & (1u << Inputs.Buttons[command])) != 0;
    void INintendoMachine.SetInput(EmulationInputSnapshot snapshot) => _input = snapshot;
    void INintendoMachine.SetOption(string key, string value)
    {
        if (!BlockKuzushiConfiguration.Defaults.ContainsKey(key)) throw new ArgumentOutOfRangeException(nameof(key));
        _ = BlockKuzushiConfiguration.Read(new Dictionary<string, string>(_runtimeOptions) { [key] = value });
        _runtimeOptions[key] = value;
    }
    void INintendoMachine.Reset(bool cold)
    {
        if (cold) { _chip.Reset(); _paddle = 0; _previousOptions = 0; }
        _resetPulse = true; _stopped = false;
    }
    void INintendoMachine.Stop() => _stopped = true;
    void INintendoMachine.SetControllerPortDevice(int port, PeripheralCategory peripheral)
    {
        if (port is < 0 or >= Settings.InputGroupCount || peripheral is not (PeripheralCategory.Joystick or PeripheralCategory.None))
            throw new ArgumentOutOfRangeException(nameof(port));
    }
    public void Dispose() => _stopped = true;
}
