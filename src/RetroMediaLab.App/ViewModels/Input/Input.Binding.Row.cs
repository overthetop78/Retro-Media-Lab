using RetroMediaLab.App.Services.Input.Emulation.Windows;
using RetroMediaLab.App.ViewModels;
using RetroMediaLab.App.Constants.Input.Bindings;
using RetroMediaLab.App.Contracts.Input;
using RetroMediaLab.App.Enums.Input;
using RetroMediaLab.App.Functions.Input.Bindings;
using RetroMediaLab.App.Localization.Extensions;
using RetroMediaLab.App.Services.Input.GameInput;
using RetroMediaLab.App.Services.Input.Midi;
using RetroMediaLab.Emulation;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;


namespace RetroMediaLab.App.ViewModels.Input;

public sealed class InputBindingRow(string id, string label, string binding, string defaultBinding) : ObservableObject
{
    private string _binding = binding;
    private InputBindingState _state;
    private InputBindingState? _configurationState;
    private bool _isExplicitlyVisible;

    public bool IsCustomized => !string.Equals(Binding, DefaultBinding, StringComparison.Ordinal);

    public bool IsExplicitlyVisible
    {
        get => _isExplicitlyVisible;
        set
        {
            if (_isExplicitlyVisible == value) return;
            _isExplicitlyVisible = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsVisible));
        }
    }

    public bool IsVisible => IsExplicitlyVisible || IsCustomized || string.IsNullOrWhiteSpace(Binding)
        || State != InputBindingState.Valid;

    public string Id { get; } = id;
    public string Label { get; } = label;
    public string DefaultBinding { get; } = defaultBinding;
    public string? OppositeDirectionId { get; init; }
    public string Binding
    {
        get => _binding;
        set
        {
            if (string.Equals(_binding, value, StringComparison.Ordinal)) return;
            _binding = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(BindingParts));
            OnPropertyChanged(nameof(ControllerDeviceName));
            OnPropertyChanged(nameof(ControllerDeviceNameVisibility));
            OnPropertyChanged(nameof(IsCustomized));
            OnPropertyChanged(nameof(IsVisible));
        }
    }
    public string ControllerDeviceName
    {
        get
        {
            var deviceId = EmulationSdk.InputProcessing.ParseControllerDeviceId(_binding);
            if (string.IsNullOrWhiteSpace(deviceId)) return string.Empty;
            return MidiShortcutInput.DeviceName(deviceId) ?? WindowsEmulationInputReader.GetControllerName(deviceId) ?? deviceId;
        }
    }
    public Visibility ControllerDeviceNameVisibility => string.IsNullOrWhiteSpace(ControllerDeviceName) ? Visibility.Collapsed : Visibility.Visible;
    public IReadOnlyList<InputBindingPart> BindingParts
    {
        get
        {
            var keyboard = InputBindingSyntax.TryRemovePrefix(_binding, InputBindingSyntaxConstants.KeyboardPrefix, out var source) ? source : _binding;
            var ordered = KeyboardChordFunctions.TryParse(keyboard, out var chord) ? KeyboardChordFunctions.Format(chord.Modifiers, chord.Keys) : _binding;
            var parts = ordered.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            return parts.Select((part, index) => new InputBindingPart(DisplayPart(part), index < parts.Length - 1 ? Visibility.Visible : Visibility.Collapsed)).ToArray();
        }
    }

    public InputBindingState State { get => _state; private set { _state = value; OnPropertyChanged(); } }
    public string StateText => LocExtension.Get(State switch
    {
        InputBindingState.Valid => "Emulation.Input.Binding.LabelValid",
        InputBindingState.Conflict => "Emulation.Input.Binding.LabelConflict",
        InputBindingState.Reserved => "Emulation.Input.Binding.LabelReserved",
        InputBindingState.Invalid => InputBindingSyntaxConstants.InvalidBindingResourceKey,
        _ => "Emulation.Input.Binding.LabelUnassigned"
    });
    public string StateIcon => State switch
    {
        InputBindingState.Valid => "✓",
        InputBindingState.Conflict => "!",
        InputBindingState.Reserved => "◆",
        InputBindingState.Invalid => InputBindingSyntaxConstants.InvalidBindingIcon,
        _ => "−"
    };

    internal void SetState(InputBindingState state)
    {
        State = _configurationState ?? state;
        OnPropertyChanged(nameof(StateText));
        OnPropertyChanged(nameof(StateIcon));
        OnPropertyChanged(nameof(IsVisible));
    }

    internal void SetConfigurationState(InputBindingState? state) => _configurationState = state;

    internal static string DisplayPart(string part)
    {
        if (InputBindingSyntax.TryRemovePrefix(part, InputBindingSyntaxConstants.KeyboardPrefix, out var keyboardSource)) part = keyboardSource;
        if (InputBindingSyntax.TryRemovePrefix(part, InputBindingSyntaxConstants.ControllerPrefix, out var controllerSource))
            return DisplayControllerPart(controllerSource);
        if (!InputBindingSyntax.TryRemovePrefix(part, InputBindingSyntaxConstants.MousePrefix, out var mouseSource)) return DisplayKeyboardPart(part);
        return mouseSource.ToLowerInvariant() switch
        {
            "left" => LocExtension.Get("Emulation.Mouse.Button.Left"),
            "right" => LocExtension.Get("Emulation.Mouse.Button.Right"),
            "middle" => LocExtension.Get("Emulation.Mouse.Button.Middle"),
            "xbutton1" => LocExtension.Get("Emulation.Mouse.Button.4"),
            "xbutton2" => LocExtension.Get("Emulation.Mouse.Button.5"),
            "wheelup" => LocExtension.Get("Emulation.Mouse.Wheel.Up"),
            "wheeldown" => LocExtension.Get("Emulation.Mouse.Wheel.Down"),
            "wheelleft" => LocExtension.Get("Emulation.Mouse.Wheel.Left"),
            "wheelright" => LocExtension.Get("Emulation.Mouse.Wheel.Right"),
            _ => part
        };
    }

    private static string DisplayKeyboardPart(string part)
    {
        if (!KeyboardChordFunctions.TryParse(part, out var chord)) return part;
        var key = chord.Keys.FirstOrDefault();
        if (chord.Keys.Count > 0 && !KeyboardChordFunctions.IsModifierKey(key)) return part;
        var label = chord.Modifiers switch
        {
            ModifierKeys.Control => LocExtension.Get("Emulation.Keyboard.Modifier.Control"),
            ModifierKeys.Alt => LocExtension.Get(key == Key.RightAlt ? "Emulation.Keyboard.Modifier.AltGr" : "Emulation.Keyboard.Modifier.Alt"),
            ModifierKeys.Shift => LocExtension.Get("Emulation.Keyboard.Modifier.Shift"),
            _ => part
        };
        return key switch
        {
            Key.LeftCtrl or Key.LeftAlt or Key.LeftShift => $"{label} ({LocExtension.Get("Emulation.Controller.Action.Left")})",
            Key.RightCtrl or Key.RightShift => $"{label} ({LocExtension.Get("Emulation.Controller.Action.Right")})",
            _ => label
        };
    }

    private static string DisplayControllerPart(string source)
    {
        const string separator = " · ";
        var segments = source.Split(':', StringSplitOptions.RemoveEmptyEntries);
        var input = segments[^1];
        var axis = Regex.Match(input, @"\AAxis([0-9]+)(Negative|Positive)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (axis.Success && int.TryParse(axis.Groups[1].Value, out int number))
            return string.Format(LocExtension.Get("Emulation.Input.Analog.Axis"), number)
                + (axis.Groups[2].Value.Equals("Negative", StringComparison.OrdinalIgnoreCase) ? " −" : " +");
        var device = segments.Length >= 3 && segments[0].Equals("xinput", StringComparison.OrdinalIgnoreCase) && int.TryParse(segments[1], out var port) ? $"X{port + 1}" : null;
        var inputName = input switch
        {
            "DPadUp" => $"D-pad{separator}{LocExtension.Get("Emulation.Controller.Action.Up")}",
            "DPadDown" => $"D-pad{separator}{LocExtension.Get("Emulation.Controller.Action.Down")}",
            "DPadLeft" => $"D-pad{separator}{LocExtension.Get("Emulation.Controller.Action.Left")}",
            "DPadRight" => $"D-pad{separator}{LocExtension.Get("Emulation.Controller.Action.Right")}",
            "LeftStickUp" => $"{LocExtension.Get("Emulation.Controller.Stick.Left")}{separator}{LocExtension.Get("Emulation.Controller.Action.Up")}",
            "LeftStickDown" => $"{LocExtension.Get("Emulation.Controller.Stick.Left")}{separator}{LocExtension.Get("Emulation.Controller.Action.Down")}",
            "LeftStickLeft" => $"{LocExtension.Get("Emulation.Controller.Stick.Left")}{separator}{LocExtension.Get("Emulation.Controller.Action.Left")}",
            "LeftStickRight" => $"{LocExtension.Get("Emulation.Controller.Stick.Left")}{separator}{LocExtension.Get("Emulation.Controller.Action.Right")}",
            "RightStickUp" => $"{LocExtension.Get("Emulation.Controller.Stick.Right")}{separator}{LocExtension.Get("Emulation.Controller.Action.Up")}",
            "RightStickDown" => $"{LocExtension.Get("Emulation.Controller.Stick.Right")}{separator}{LocExtension.Get("Emulation.Controller.Action.Down")}",
            "RightStickLeft" => $"{LocExtension.Get("Emulation.Controller.Stick.Right")}{separator}{LocExtension.Get("Emulation.Controller.Action.Left")}",
            "RightStickRight" => $"{LocExtension.Get("Emulation.Controller.Stick.Right")}{separator}{LocExtension.Get("Emulation.Controller.Action.Right")}",
            "ButtonA" => "A", "ButtonB" => "B", "ButtonX" => "X", "ButtonY" => "Y",
            "View" => "View", "Menu" => "Menu", "LeftShoulder" => "LB", "RightShoulder" => "RB",
            "LeftTrigger" => "LT", "RightTrigger" => "RT", "LeftStickClick" => "L3", "RightStickClick" => "R3",
            "XboxButton" => "Xbox",
            _ => input
        };
        return device is null ? inputName : $"{device}{separator}{inputName}";
    }
}
