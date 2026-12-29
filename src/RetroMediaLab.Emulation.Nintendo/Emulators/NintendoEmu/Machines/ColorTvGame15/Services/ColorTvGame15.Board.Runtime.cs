using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Functions;
using ConfigurationConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Constants.ColorTvGame15ConfigurationConstants;
using InputConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Constants.ColorTvGame15InputConstants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15;

/// <summary>Commandes et formats propres à la Color TV-Game 15, raccordés au contrat NintendoEmu.</summary>
internal sealed partial class ColorTvGame15Board : INintendoMachine
{
    private readonly Dictionary<string, string> _runtimeOptions = new(StringComparer.Ordinal);
    private EmulationInputSnapshot _runtimeInput = EmulationInputSnapshot.Empty;
    private ushort _leftPosition = ConfigurationConstants.InitialPaddlePosition;
    private ushort _rightPosition = ConfigurationConstants.InitialPaddlePosition;
    private bool _resetPulse;
    private bool _stopped;
    private uint _previousSwitchButtons;

    internal ColorTvGame15Board(IReadOnlyDictionary<string, string>? options)
        : this(ColorTvGame15Configuration.Read(options).Revision, Random.Shared.Next())
    {
        foreach (var option in ColorTvGame15Configuration.Defaults) _runtimeOptions[option.Key] = option.Value;
        foreach (var option in options ?? new Dictionary<string, string>()) _runtimeOptions[option.Key] = option.Value;
    }

    int INintendoMachine.Width => Width;
    int INintendoMachine.Height => Height;
    int INintendoMachine.Pitch => Width * ConfigurationConstants.VideoBytesPerPixel;
    EmulationPixelFormat INintendoMachine.PixelFormat => EmulationPixelFormat.Xrgb8888;
    float INintendoMachine.AspectRatio => ConfigurationConstants.VideoAspectRatio;
    double INintendoMachine.FramesPerSecond => FramesPerSecond;
    int INintendoMachine.SampleRate => SampleRate;
    EmulationAudioChannelLayout INintendoMachine.AudioChannelLayout => EmulationAudioChannelLayout.Mono;
    EmulationVideoStandard? INintendoMachine.Region => EmulationVideoStandard.Ntsc;
    ReadOnlyMemory<byte> INintendoMachine.Video => Video;
    ReadOnlyMemory<short> INintendoMachine.Audio => Audio;
    bool INintendoMachine.SupportsPointerCapture => true;
    IReadOnlyList<CoreOption> INintendoMachine.Options => ColorTvGame15Configuration.RuntimeOptions(_runtimeOptions);

    void INintendoMachine.RunFrame()
    {
        if (_stopped) return;
        var left = Controller(0);
        var right = Controller(1);
        var options = Controller(ConfigurationConstants.OptionsGroup);
        var pressed = options.Buttons & ~_previousSwitchButtons;
        _previousSwitchButtons = options.Buttons;
        if (Rising(InputConstants.NextGame))
            _runtimeOptions[ConfigurationConstants.Game] = _runtimeOptions[ConfigurationConstants.Game] switch
            {
                ConfigurationConstants.TennisA => ConfigurationConstants.TennisB,
                ConfigurationConstants.TennisB => ConfigurationConstants.HockeyA,
                ConfigurationConstants.HockeyA => ConfigurationConstants.HockeyB,
                ConfigurationConstants.HockeyB => ConfigurationConstants.VolleyballA,
                ConfigurationConstants.VolleyballA => ConfigurationConstants.VolleyballB,
                ConfigurationConstants.VolleyballB => ConfigurationConstants.PingPong,
                ConfigurationConstants.PingPong => ConfigurationConstants.Shooting,
                _ => ConfigurationConstants.TennisA
            };
        Toggle(InputConstants.Doubles, ConfigurationConstants.Doubles);
        Toggle(InputConstants.SmallLeft, ConfigurationConstants.SmallLeftPaddle);
        Toggle(InputConstants.SmallRight, ConfigurationConstants.SmallRightPaddle);
        Toggle(InputConstants.FastBall, ConfigurationConstants.FastBall);
        var settings = ColorTvGame15Configuration.Read(_runtimeOptions);
        var leftPointer = Pointer(0).DeltaY;
        var rightPointer = Pointer(1).DeltaY;
        _leftPosition = Position(_leftPosition, left, leftPointer);
        _rightPosition = Position(_rightPosition, right, rightPointer);
        SetInput(new(settings.Switches, _resetPulse || Pressed(options, ConfigurationConstants.ResetButtonIndex), Direction(left, leftPointer),
            Direction(right, rightPointer), _leftPosition, _rightPosition, Pressed(options, InputConstants.Buttons[InputConstants.Fire])));
        RunFrame();
        _resetPulse = false;
        _runtimeInput = _runtimeInput with
        {
            Pointer = _runtimeInput.Pointer with { DeltaX = 0, DeltaY = 0 }, Pointers = []
        };

        bool Rising(string command) => (pressed & (1u << InputConstants.Buttons[command])) != 0;
        void Toggle(string command, string key)
        {
            if (Rising(command)) _runtimeOptions[key] = (!bool.Parse(_runtimeOptions[key])).ToString();
        }
    }

    private EmulationControllerState Controller(int port) => port < _runtimeInput.Controllers.Count
        ? _runtimeInput.Controllers[port] : EmulationControllerState.Empty;
    private EmulationPointerState Pointer(int port) => port < _runtimeInput.Pointers.Count ? _runtimeInput.Pointers[port]
        : port == 0 ? _runtimeInput.Pointer : EmulationInputSnapshot.Empty.Pointer;
    private static bool Pressed(EmulationControllerState controller, int index) => (controller.Buttons & (1u << index)) != 0;
    private static int Direction(EmulationControllerState controller, int pointerDelta)
    {
        var direction = (Pressed(controller, ConfigurationConstants.DownButtonIndex) ? 1 : 0)
            - (Pressed(controller, ConfigurationConstants.UpButtonIndex) ? 1 : 0);
        return direction != 0 ? direction : controller.LeftY != 0 ? Math.Sign(controller.LeftY) : Math.Sign(pointerDelta);
    }
    private static ushort Position(ushort position, EmulationControllerState controller, int pointerDelta)
    {
        if (controller.Controls.ContainsKey(InputConstants.AnalogAxis)) return (ushort)(controller.LeftY - short.MinValue);
        return (ushort)Math.Clamp(position + Direction(controller, 0) * ConfigurationConstants.KeyboardPaddleStep
            + (long)pointerDelta * ConfigurationConstants.PointerPaddleStep, ushort.MinValue, ushort.MaxValue);
    }

    void INintendoMachine.SetInput(EmulationInputSnapshot snapshot) => _runtimeInput = snapshot;
    void INintendoMachine.SetOption(string key, string value)
    {
        if (!ColorTvGame15Configuration.Defaults.ContainsKey(key)) throw new ArgumentOutOfRangeException(nameof(key));
        var next = new Dictionary<string, string>(_runtimeOptions, StringComparer.Ordinal) { [key] = value };
        _ = ColorTvGame15Configuration.Read(next);
        _runtimeOptions[key] = value;
    }
    void INintendoMachine.Reset(bool cold)
    {
        if (cold) Reset();
        _resetPulse = true;
        _stopped = false;
    }
    void INintendoMachine.Stop() => _stopped = true;
    void INintendoMachine.SetControllerPortDevice(int port, PeripheralCategory peripheral)
    {
        if (port is < 0 or >= ConfigurationConstants.InputGroupCount || peripheral is not (PeripheralCategory.Joystick or PeripheralCategory.None))
            throw new ArgumentOutOfRangeException(nameof(port));
    }
    public void Dispose() { _stopped = true; _runtimeInput = EmulationInputSnapshot.Empty; }
}
