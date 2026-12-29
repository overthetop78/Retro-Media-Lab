using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Functions;
using BoardConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants.Racing112BoardConstants;
using Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants.Racing112ConfigurationConstants;
using Inputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants.Racing112InputConstants;
using MitsubishiChip = RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Services.M58820P;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112;

internal sealed partial class ColorTvGameRacing112Board : INintendoMachine
{
    private readonly Dictionary<string, string> _runtimeOptions = new(StringComparer.Ordinal);
    private EmulationInputSnapshot _input = EmulationInputSnapshot.Empty;
    private uint _previousOptions, _previousDriver;
    private short _left, _right;
    private bool _highGear, _resetPulse, _stopped;

    internal ColorTvGameRacing112Board(IReadOnlyDictionary<string, string>? options) : this(Random.Shared.Next())
    {
        foreach (var option in Racing112Configuration.Defaults) _runtimeOptions[option.Key] = option.Value;
        foreach (var option in options ?? new Dictionary<string, string>()) _runtimeOptions[option.Key] = option.Value;
        _ = Racing112Configuration.Read(_runtimeOptions);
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
    IReadOnlyList<CoreOption> INintendoMachine.Options => Racing112Configuration.RuntimeOptions(_runtimeOptions);

    void INintendoMachine.RunFrame()
    {
        if (_stopped) return;
        var driver = Controller(0);
        var second = Controller(1);
        var options = Controller(Settings.OptionsGroup);
        var pressed = options.Buttons & ~_previousOptions;
        _previousOptions = options.Buttons;
        if (Rising(Inputs.NextCourse))
            _runtimeOptions[Settings.Course] = _runtimeOptions[Settings.Course] switch
            {
                Settings.Wide => Settings.Narrow,
                Settings.Narrow => Settings.TwoPlayers,
                _ => Settings.Wide
            };
        if (Rising(Inputs.NextSpeed))
            _runtimeOptions[Settings.Speed] = _runtimeOptions[Settings.Speed] switch
            {
                Settings.Low => Settings.Medium,
                Settings.Medium => Settings.High,
                _ => _runtimeOptions[Settings.Course] == Settings.TwoPlayers ? Settings.Low : Settings.Medium
            };
        if (_runtimeOptions[Settings.Course] != Settings.TwoPlayers && _runtimeOptions[Settings.Speed] == Settings.Low)
            _runtimeOptions[Settings.Speed] = Settings.Medium;
        Toggle(Inputs.Zigzag, Settings.Zigzag);
        Toggle(Inputs.GuardRail, Settings.GuardRail);
        Toggle(Inputs.BadRoad, Settings.BadRoad);
        Toggle(Inputs.Traffic, Settings.Traffic);
        if ((driver.Buttons & ~_previousDriver & (1u << Inputs.Buttons[Inputs.Gear])) != 0) _highGear = !_highGear;
        _previousDriver = driver.Buttons;
        var firstDelta = _input.Pointers.Count > 0 ? _input.Pointers[0].DeltaX : _input.Pointer.DeltaX;
        var secondDelta = _input.Pointers.Count > 1 ? _input.Pointers[1].DeltaX : 0;
        _left = Steering(_left, driver, firstDelta);
        _right = Steering(_right, second, secondDelta);
        var settings = Racing112Configuration.Read(_runtimeOptions);
        SetInput(settings, _left, _right, _highGear, _resetPulse || Pressed(options, Inputs.Reset));
        RunFrame();
        _resetPulse = false;
        _input = _input with { Pointer = _input.Pointer with { DeltaX = 0, DeltaY = 0 }, Pointers = [] };

        bool Rising(string key) => (pressed & (1u << Inputs.Buttons[key])) != 0;
        void Toggle(string command, string key) { if (Rising(command)) _runtimeOptions[key] = (!bool.Parse(_runtimeOptions[key])).ToString(); }
    }

    private EmulationControllerState Controller(int port) => port < _input.Controllers.Count ? _input.Controllers[port] : EmulationControllerState.Empty;
    private static bool Pressed(EmulationControllerState controller, string command) => (controller.Buttons & (1u << Inputs.Buttons[command])) != 0;
    private static short Steering(short previous, EmulationControllerState controller, int pointerDelta)
    {
        if (controller.Controls.ContainsKey(Inputs.AnalogAxis)) return controller.LeftY;
        var direction = (Pressed(controller, Inputs.Down) ? 1 : 0) - (Pressed(controller, Inputs.Up) ? 1 : 0);
        return (short)Math.Clamp(previous + direction * BoardConstants.SteeringStep + (long)pointerDelta * BoardConstants.PointerStep, short.MinValue, short.MaxValue);
    }
    void INintendoMachine.SetInput(EmulationInputSnapshot snapshot) => _input = snapshot;
    void INintendoMachine.SetOption(string key, string value)
    {
        if (!Racing112Configuration.Defaults.ContainsKey(key)) throw new ArgumentOutOfRangeException(nameof(key));
        var next = new Dictionary<string, string>(_runtimeOptions) { [key] = value };
        _ = Racing112Configuration.Read(next);
        _runtimeOptions[key] = value;
    }
    void INintendoMachine.Reset(bool cold)
    {
        if (cold) { _chip.Reset(); _highGear = false; _left = _right = 0; _previousDriver = _previousOptions = 0; }
        _resetPulse = true;
        _stopped = false;
    }
    void INintendoMachine.Stop() => _stopped = true;
    void INintendoMachine.SetControllerPortDevice(int port, PeripheralCategory peripheral)
    {
        if (port is < 0 or >= Settings.InputGroupCount || peripheral is not (PeripheralCategory.Joystick or PeripheralCategory.None))
            throw new ArgumentOutOfRangeException(nameof(port));
    }
    public void Dispose() { _stopped = true; _input = EmulationInputSnapshot.Empty; }
}
