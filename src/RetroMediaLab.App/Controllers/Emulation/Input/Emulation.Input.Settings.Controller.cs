using RetroMediaLab.App.Constants.Emulation;
using RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.App.Constants.Controls.Visual;
using RetroMediaLab.App.Contracts.Emulation.Controllers;
using RetroMediaLab.App.Contracts.Emulation.Settings;
using RetroMediaLab.App.Enums.Input;
using RetroMediaLab.App.Functions.Input.Bindings;
using RetroMediaLab.App.Functions.Input.Keyboard;
using RetroMediaLab.App.Functions.Views.Emulation.Settings;
using RetroMediaLab.App.Localization.Extensions;
using RetroMediaLab.App.Views.Controls.Emulation.Input;
using RetroMediaLab.App.Views.Controls.Emulation.Options;
using RetroMediaLab.App.Views.Controls.Options;
using RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
using RetroMediaLab.App.Services.Input.ControllerVisualization;
using RetroMediaLab.App.Enums.Input.ControllerVisualization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RetroMediaLab.Emulation;


namespace RetroMediaLab.App.Controllers.Emulation.Input;

internal sealed class EmulationInputSettingsController
{
    private readonly IEmulationInputSettingsManager _manager;
    private readonly IReadOnlyList<string> _reservedBindings;
    private InputBindingEditor? _keyboard;
    private InputBindingEditor? _mouse;
    private ControllerVisualizer? _mouseDrawing;
    private EmulationPeripheralPreviewController? _mousePreview;
    private IReadOnlyList<EmulationControllerPortEditor> _ports = [];
    private Dictionary<int, EmulationControllerPort> _portDefinitions = new();
    private readonly Dictionary<int, (string ControllerId, string? VisualId)> _activePortPeripherals = new();
    private EmulationInputSettings _settings = new(null, null, []);
    private string? _moduleId;
    private string? _machineId;
    private IEmulationConfiguration? _loadedConfiguration;

    internal EmulationInputSettingsController(IEmulationInputSettingsManager manager, IEnumerable<string>? reservedBindings = null)
    {
        _manager = manager;
        _reservedBindings = (reservedBindings ?? RetroMediaLab.Infrastructure.Settings.Emulation.EmulationShortcutDefaults.Values.Values).ToArray();
    }

    internal InputBindingEditor? PresentationKeyboard => _keyboard;
    internal InputBindingEditor? PresentationMouse => _mouse;
    internal ControllerVisualizer? PresentationMouseDrawing => _mouseDrawing;
    internal IReadOnlyList<EmulationControllerPortEditor> PresentationPorts => _ports;
    internal string PresentationKeyboardHint => _settings.Keyboard?.Definitions.Count > 0
        ? string.Empty : LocExtension.Get("Emulation.Keyboard.SpecialKeysOnlyHint");
    internal ImageSource? PresentationKeyboardArtwork =>
        PeripheralArtworkPreviewService.Create(_settings.Keyboard?.DefaultVisualId);
    internal event EventHandler? SettingsChanged;
    internal bool HasErrors => _keyboard?.HasErrors == true || _mouse?.HasErrors == true || _ports.Any(port => port.Bindings.HasErrors);

    internal UIElement CreateContent(EmulationMachineTab tab, IEmulationConfiguration configuration, IReadOnlyList<EmulationSettingsControlField> fields)
    {
        if (!ReferenceEquals(_loadedConfiguration, configuration))
        {
            _mousePreview?.Dispose();
            _mousePreview = null;
            foreach (var port in _ports) port.Dispose();
            _loadedConfiguration = configuration;
            _moduleId = configuration.ModuleId;
            _machineId = configuration.MachineId;
            _keyboard = null;
            _mouse = null;
            _mouseDrawing = null;
            _ports = [];
            _portDefinitions = new Dictionary<int, EmulationControllerPort>();
            _activePortPeripherals.Clear();
            _settings = _manager.DescribeInputSettings(configuration);
        }
        return tab switch
        {
            EmulationMachineTab.Keyboard => CreateKeyboardView(),
            EmulationMachineTab.Mouse => CreateMouseView(fields),
            EmulationMachineTab.Controllers => CreateControllersView(fields),
            _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
        };
    }

    internal IEmulationConfiguration Apply(
        IEmulationConfiguration configuration)
    {
        if (HasErrors)
            return configuration;

        if (_loadedConfiguration is null
            || _loadedConfiguration.ModuleId != configuration.ModuleId
            || _loadedConfiguration.MachineId != configuration.MachineId
            || _loadedConfiguration.Id != configuration.Id)
        {
            return configuration;
        }

        var keyboard = ReadKeyboardBindings(
            _settings.Keyboard,
            _keyboard);

        var mouse = ReadBindings(
            _settings.Mouse,
            _mouse);

        var ports = _ports.Count == 0
            ? _settings.ControllerPorts
            : _ports.Select(ReadPort).ToArray();

        _settings = new EmulationInputSettings(
            keyboard,
            mouse,
            ports);

        return _manager.ApplyInputSettings(
            configuration,
            _settings);
    }

    internal ValueTask SaveAsync(IEmulationConfiguration configuration, CancellationToken cancellationToken = default)
    {
        RetroMediaLab.App.Services.Emulation.EmulationVideoPresentationProfiles.Store.Get(configuration.ModuleId, configuration.Id);
        return _manager.SaveInputSettingsAsync(configuration, cancellationToken);
    }

    private UIElement CreateKeyboardView()
    {
        _keyboard = CreateEditor(
            _settings.Keyboard,
            allowIdentityKeyboardBindings: true);

        var artwork =
            PeripheralArtworkPreviewService.Create(
                _settings.Keyboard?.DefaultVisualId);

        return EmulationSettingsLayout.KeyboardSettingsPage(
            _keyboard,
            _settings.Keyboard?.Definitions.Count > 0
                ? string.Empty
                : LocExtension.Get(
                    "Emulation.Keyboard.SpecialKeysOnlyHint"),
            keyboardArtwork: artwork);
    }

    private UIElement CreateMouseView(
        IReadOnlyList<EmulationSettingsControlField> fields)
    {
        _mousePreview?.Dispose();
        _mousePreview = null;
        _mouse = CreateEditor(_settings.Mouse);

        ControllerVisualizer? visualizer = null;

        var mouseSettings = _settings.Mouse;

        var peripheralId =
            mouseSettings?.DefaultVisualId;

        if (mouseSettings is not null
            && peripheralId is not null
            && mouseSettings.CompatibleVisualIds?
                .Contains(peripheralId) == true
            && PeripheralArtworkResolver
                .IsAvailable(peripheralId))
        {
            var editor = _mouse;

            visualizer = new ControllerVisualizer
            {
                Mode = PeripheralVisualizationMode.Emulated,

                PeripheralId = peripheralId,

                ControlBindings =
                    mouseSettings.GetControlBindings(peripheralId),

                BitmapCommands =
                    mouseSettings.VisualCommandIds
            };


            visualizer.CommandClicked += commandId =>
            {
                editor.SelectBinding(commandId);
            };

            _mousePreview = new EmulationPeripheralPreviewController(editor, visualizer);
        }

        _mouseDrawing = visualizer;

        return EmulationSettingsLayout.MouseSettingsPage(
            fields,
            null,
            _mouse,
            visualizer: visualizer);
    }

    private UIElement CreateControllersView(IReadOnlyList<EmulationSettingsControlField> fields)
    {
        foreach (var port in _ports) port.Dispose();
        _portDefinitions = _settings.ControllerPorts.ToDictionary(port => port.Number);
        _ports = _settings.ControllerPorts.Select(CreatePort).ToArray();
        var section = new EmulationControllerSettingsSection();
        var view = fields.Count == 0 ? section.Build(_ports.Select(port => port.Settings).ToArray()) : section.Build(_ports.Select(port => port.Settings).ToArray(), fields, LocExtension.Get("Emulation.Input.Behavior"), ControlVisualConstants.GameControllerGlyph);
        return view;
    }

    private InputBindingEditor CreateEditor(EmulationInputBindingSet? set, bool allowIdentityKeyboardBindings = false)
    {
        var editor = new InputBindingEditor();
        editor.SetReservedBindings(_reservedBindings);
        editor.BindingsChanged += (_, _) => SettingsChanged?.Invoke(this, EventArgs.Empty);
        editor.ConfigurePresentation(LocExtension.Get("Emulation.Input.Actions"), LocExtension.Get("Emulation.Input.Binding.Search"));
        if (set is null) return editor;
        editor.ConfigureCaptureSources(InputCaptureSources.Keyboard | InputCaptureSources.Mouse | InputCaptureSources.Controller, set.PrefixKeyboardSource, allowIdentityKeyboardBindings);
        editor.SetRows(set.Definitions, set.Values, _moduleId);
        return editor;
    }

    private EmulationControllerPortEditor CreatePort(EmulationControllerPort port)
    {
        _activePortPeripherals[port.Number] = (port.SelectedControllerId, port.VisualId ?? port.ControllerChoices.FirstOrDefault(choice => choice.Id == port.SelectedControllerId)?.DefaultVisualId);
        var editor = EmulationControllerSettingsSection.CreatePort(port.Number,
            InputCaptureSources.Keyboard | InputCaptureSources.Mouse | InputCaptureSources.Controller, port.Bindings.PrefixKeyboardSource,
            LocExtension.Get("Emulation.Input.Actions"),
            LocExtension.Get("Emulation.Input.Binding.Search"),
            _moduleId ?? string.Empty, _machineId ?? string.Empty);
        var choices = port.ControllerChoices.Select(choice => new EmulationControllerChoiceView(choice, choice.InvariantDisplayValue ?? LocExtension.GetForModule(_moduleId, choice.DisplayResourceKey))).ToArray();
        if (choices.Length > 0 && choices.All(choice => choice.Choice.Category != PeripheralHardwareCategory.Unspecified))
        {
            var categories = choices.GroupBy(choice => choice.Choice.Category).Select(group => new EmulationControllerCategoryChoiceView(
                group.Key, LocExtension.Get(group.Key switch
                {
                    PeripheralHardwareCategory.None => "Emulation.Controller.None",
                    PeripheralHardwareCategory.Gamepad => "Controllers.Enum.Gamepad",
                    PeripheralHardwareCategory.Keyboard => "Emulation.Tab.Keyboard",
                    PeripheralHardwareCategory.Mouse => "Emulation.Tab.Mouse",
                    _ => "Emulation.Controller.Category." + group.Key
                }), group.Select(choice => choice.Choice).ToArray())).ToArray();
            editor.Type.ItemsSource = categories;
            editor.Type.DisplayMemberPath = nameof(EmulationControllerCategoryChoiceView.DisplayName);
            editor.Type.SelectedItem = categories.FirstOrDefault(category => category.Choices.Any(choice => choice.Id == port.SelectedControllerId)) ?? categories.FirstOrDefault();
        }
        else
        {
            editor.Type.ItemsSource = choices;
            editor.Type.DisplayMemberPath = nameof(EmulationControllerChoiceView.DisplayName);
            editor.Type.SelectedItem = choices.FirstOrDefault(choice => choice.Choice.Id == port.SelectedControllerId) ?? choices.FirstOrDefault();
        }
        editor.DisplayName = port.DisplayName;
        editor.DisplayNumber = port.DisplayNumber;
        editor.IsUsb = port.IsUsb;
        editor.PhysicalDeviceId = port.PhysicalDeviceId;
        editor.Outputs.SetBindings(port.OutputBindings);
        editor.Bindings.SetReservedBindings(_reservedBindings);
        editor.DeadZonePercent = port.DeadZonePercent;
        editor.Bindings.SetRows(port.Bindings.Definitions, port.Bindings.Values, _moduleId);
        UpdateControllerBindings(editor, port.VisualId, preferredControllerId: port.SelectedControllerId);
        var updatingSelection = false;
        void UpdateSelection(Action update)
        {
            if (updatingSelection) return;
            updatingSelection = true;
            try { update(); }
            finally { updatingSelection = false; }
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
        void NotifyBindingsChanged(object? sender, EventArgs args)
        {
            if (!updatingSelection) SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
        editor.Type.SelectionChanged += (_, _) => UpdateSelection(() => UpdateControllerBindings(editor));
        editor.Visual.SelectionChanged += (_, _) => UpdateSelection(() => UpdateControllerVisualProfile(editor));
        editor.Bindings.BindingsChanged += NotifyBindingsChanged;
        editor.Outputs.BindingsChanged += NotifyBindingsChanged;
        return editor;
    }

    private void UpdateControllerBindings(EmulationControllerPortEditor editor, string? preferredVisualId = null, string? preferredControllerId = null)
    {
        CapturePortBindings(editor);
        UpdateControllerVisuals(editor, preferredVisualId, preferredControllerId);
        UpdateControllerVisualProfile(editor);
    }

    private static void UpdateControllerVisuals(
        EmulationControllerPortEditor editor,
        string? preferredVisualId = null,
        string? preferredControllerId = null)
    {
        var choices =
            new List<EmulationControllerVisualChoiceView>();

        void AddChoices(EmulationControllerChoice controller)
        {
            var compatibleIds =
                controller.CompatibleVisualIds ?? [];

            if (compatibleIds.Count == 0)
            {
                choices.Add(new(
                    controller.Id,
                    controller.InvariantDisplayValue
                        ?? LocExtension.GetForModule(
                            editor.ModuleId,
                            controller.DisplayResourceKey),
                    controller,
                    null));

                return;
            }

            foreach (var peripheralId in
                compatibleIds.Distinct(StringComparer.Ordinal))
            {
                var displayName = ResolveName(
                    peripheralId,
                    controller);

                choices.Add(new(
                    controller.Id + EmulationInputSettingsConstants.ControllerVisualChoiceKeySeparator + peripheralId,
                    displayName,
                    controller,
                    peripheralId));
            }
        }

        string ResolveName(
            string peripheralId,
            EmulationControllerChoice controller)
        {
            if (controller.EmulatedPeripherals.TryGetValue(peripheralId, out var definition)
                || PeripheralHardwareCatalog.TryGet(peripheralId, out definition))
            {
                var name = definition.EffectiveDisplayName;

                return name.IsInvariant
                    ? name.Value
                    : LocExtension.Get(name.Value);
            }

            var resourceKey =
                EmulationInputSettingsConstants.ControllerVisualResourceKeyPrefix
                + peripheralId;

            var translated = LocExtension.Get(resourceKey);

            if (!string.IsNullOrWhiteSpace(translated)
                && translated != resourceKey)
            {
                return translated;
            }

            return controller.InvariantDisplayValue
                ?? LocExtension.GetForModule(
                    editor.ModuleId,
                    controller.DisplayResourceKey);
        }

        switch (editor.Type.SelectedItem)
        {
            case EmulationControllerCategoryChoiceView category:

                foreach (var controller in category.Choices)
                    AddChoices(controller);

                break;

            case EmulationControllerChoiceView selected:

                AddChoices(selected.Choice);

                break;
        }

        editor.Visual.ItemTemplate = null;

        editor.Visual.DisplayMemberPath =
            nameof(EmulationControllerVisualChoiceView.Value);

        editor.Visual.SelectedValuePath =
            nameof(EmulationControllerVisualChoiceView.Key);

        editor.Visual.ItemsSource = choices;

        editor.Visual.SelectedItem =
            choices.FirstOrDefault(choice =>
                choice.ControllerChoice.Id == preferredControllerId
                && choice.VisualId == preferredVisualId)

            ?? choices.FirstOrDefault(choice =>
                choice.ControllerChoice.Id == preferredControllerId
                && choice.VisualId
                    == choice.ControllerChoice.DefaultVisualId)

            ?? choices.FirstOrDefault(choice =>
                choice.ControllerChoice.Id == preferredControllerId)

            ?? choices.FirstOrDefault(choice =>
                preferredVisualId is not null
                && choice.VisualId == preferredVisualId)

            ?? choices.FirstOrDefault(choice =>
                choice.VisualId
                    == choice.ControllerChoice.DefaultVisualId)

            ?? choices.FirstOrDefault();

        editor.Visual.IsEnabled = choices.Count > 1;
    }

    private void UpdateControllerVisualProfile(
        EmulationControllerPortEditor editor)
    {
        var current = CapturePortBindings(editor);

        var selectedChoice =
            editor.SelectedControllerChoice;

        var peripheralId =
            editor.SelectedVisualId;

        var separateTab =
            editor.IsUsb
            && selectedChoice?.Id is
                EmulationInputSettingsConstants.KeyboardControllerId or EmulationInputSettingsConstants.MouseControllerId or EmulationInputSettingsConstants.NetPlayControllerId;

        editor.Availability.Text = separateTab
            ? LocExtension.Get(
                selectedChoice!.Id == EmulationInputSettingsConstants.MouseControllerId
                    ? EmulationInputSettingsConstants.ConfigureInMouseTabResourceKey
                    : EmulationInputSettingsConstants.ConfigureInKeyboardTabResourceKey)
            : string.Empty;

        editor.Availability.Visibility =
            separateTab
                ? Visibility.Visible
                : Visibility.Collapsed;

        IReadOnlyList<InputBindingDefinition> definitions =
            selectedChoice?.BindingDefinitions ?? [];

        if (peripheralId is not null
            && selectedChoice?.VisualBindingDefinitions?.TryGetValue(
                peripheralId,
                out var specificDefinitions) == true)
        {
            definitions = specificDefinitions;
        }

        var identity = (selectedChoice?.Id ?? string.Empty, peripheralId);
        var previous = _activePortPeripherals[editor.Number];
        if (previous != identity)
        {
            current = _portDefinitions[editor.Number].BindingProfiles
                .FirstOrDefault(profile => profile.ControllerId == identity.Item1 && profile.VisualId == identity.Item2)?.Values
                ?? new Dictionary<string, string>(StringComparer.Ordinal);
        }
        _activePortPeripherals[editor.Number] = identity;

        editor.Bindings.SetRows(
            definitions,
            current,
            _moduleId);

        editor.Bindings.IsEnabled = true;

        editor.Bindings.Visibility =
            separateTab || definitions.Count == 0
                ? Visibility.Collapsed
                : Visibility.Visible;

        IReadOnlyList<EmulationControllerOutputDefinition>?
            outputs = null;

        if (peripheralId is not null
            && selectedChoice?.VisualOutputDefinitions?.TryGetValue(
                peripheralId,
                out var specificOutputs) == true)
        {
            outputs = specificOutputs;
        }

        editor.Outputs.SetDefinitions(
            outputs,
            _moduleId);

        editor.SetPeripheral(
            peripheralId,
            selectedChoice?.GetControlBindings(peripheralId) ?? [],
            peripheralId is not null ? selectedChoice?.EmulatedPeripherals.GetValueOrDefault(peripheralId) : null);

    }

    private static EmulationInputBindingSet? ReadBindings(EmulationInputBindingSet? original, InputBindingEditor? editor) => original is null || editor is null ? original : original with
    {
        Values = editor.Rows.ToDictionary(row => row.Id, row => NormalizeSourceBinding(row.Binding), StringComparer.Ordinal)
    };

    private static EmulationInputBindingSet? ReadKeyboardBindings(EmulationInputBindingSet? original, InputBindingEditor? editor) => original is null || editor is null ? original : original with
    {
        Values = editor.Rows.ToDictionary(row => row.Id, row => NormalizeKeyboardBinding(row.Binding), StringComparer.Ordinal)
    };

    private static string NormalizeKeyboardBinding(string binding)
    {
        if (string.IsNullOrWhiteSpace(binding)) return string.Empty;
        if (binding.Split('+').Any(part => part.StartsWith("Mouse:", StringComparison.OrdinalIgnoreCase) || part.StartsWith("Controller:", StringComparison.OrdinalIgnoreCase))) return NormalizeSourceBinding(binding);
        binding = string.Join("+", binding.Split('+', StringSplitOptions.TrimEntries).Select(part => InputBindingSyntax.TryRemovePrefix(part, "Keyboard:", out var source) ? source : part));
        if (!KeyboardChordFunctions.TryParse(binding, out var chord)) return string.Empty;
        var parts = new List<string>();
        var explicitModifiers = chord.Keys.Aggregate(System.Windows.Input.ModifierKeys.None, (value, key) => value | KeyboardChordFunctions.ModifierForKey(key));
        var prefix = KeyboardChordFunctions.Format(chord.Modifiers & ~explicitModifiers, []);
        if (prefix.Length > 0) parts.Add(prefix);
        foreach (var key in chord.Keys)
        {
            if (!EmulationKeyMapper.TryMap(key, out var mapped)) return string.Empty;
            parts.Add(mapped.ToString());
        }
        return string.Join("+", parts);
    }

    private static string NormalizeSourceBinding(string binding) => string.Join("+", binding.Split('+', StringSplitOptions.TrimEntries).Select(part =>
    {
        if (RetroMediaLab.App.Constants.Input.Controllers.ControllerInputConstants.LegacyButtonNames.Contains(part, StringComparer.OrdinalIgnoreCase)) return part;
        if (part.StartsWith("Mouse:", StringComparison.OrdinalIgnoreCase) || part.StartsWith("Controller:", StringComparison.OrdinalIgnoreCase)) return part;
        var key = InputBindingSyntax.TryRemovePrefix(part, "Keyboard:", out var source) ? source : part;
        var normalized = NormalizeKeyboardBinding(key);
        return normalized.Length == 0 ? string.Empty : "Keyboard:" + normalized;
    }));

    private IReadOnlyDictionary<string, string> CapturePortBindings(EmulationControllerPortEditor editor)
    {
        var port = _portDefinitions[editor.Number];
        var values = editor.Bindings.Rows.ToDictionary(
            row => row.Id, row => NormalizeSourceBinding(row.Binding), StringComparer.Ordinal);
        var identity = _activePortPeripherals[editor.Number];
        var profiles = port.BindingProfiles
            .Where(profile => profile.ControllerId != identity.ControllerId || profile.VisualId != identity.VisualId)
            .Append(new EmulationControllerBindingProfile(identity.ControllerId, identity.VisualId, values))
            .ToArray();
        _portDefinitions[editor.Number] = port with
        {
            Bindings = port.Bindings with { Values = values },
            BindingProfiles = profiles
        };
        return values;
    }

    private EmulationControllerPort ReadPort(EmulationControllerPortEditor editor)
    {
        var values = CapturePortBindings(editor);
        var original = _portDefinitions[editor.Number];
        var selected = editor.SelectedControllerChoice;
        var choice = selected?.Id ?? string.Empty;
        var bindings = original.Bindings with
        {
            Definitions = editor.SelectedVisualId is { } visualId && selected?.VisualBindingDefinitions?.TryGetValue(visualId, out var definitions) == true
                ? definitions : selected?.BindingDefinitions ?? original.Bindings.Definitions,
            Values = values
        };
        return original with
        {
            SelectedControllerId = choice,
            PhysicalDeviceId = editor.PhysicalDeviceId,
            Bindings = bindings,
            DeadZonePercent = editor.DeadZonePercent,
            VisualId = editor.SelectedVisualId,
            OutputBindings = editor.Outputs.Values
        };
    }

    private static InputCaptureSources ToCaptureSources(EmulationInputSource sources)
    {
        var result = (InputCaptureSources)0;
        if (sources.HasFlag(EmulationInputSource.Keyboard)) result |= InputCaptureSources.Keyboard;
        if (sources.HasFlag(EmulationInputSource.Mouse)) result |= InputCaptureSources.Mouse;
        if (sources.HasFlag(EmulationInputSource.Controller)) result |= InputCaptureSources.Controller;
        return result;
    }
}
