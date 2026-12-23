using RetroMediaLab.Infrastructure.Settings;
using RetroMediaLab.App.Constants.Controls.Visual;
using RetroMediaLab.App.Controllers.Emulation.Machine;
using RetroMediaLab.App.Contracts.Emulation.Configurations;
using RetroMediaLab.App.Localization.Extensions;
using RetroMediaLab.App.Services.Emulation;
using RetroMediaLab.App.Views.Controls.Common;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using RetroMediaLab.Emulation;


namespace RetroMediaLab.App.Views.Controls.Emulation.Machine;

public sealed partial class EmulationSection : UserControl
{
    private readonly EmulationConfigurationSelector _selectorRows = new();
    private readonly TextBlock _selectorCollapsedText = new();
    private readonly Border _selectorFrame = new();
    private readonly Button _selectorToggle = new();
    private readonly Button _open = new() { MinWidth = 130 };
    private readonly TabControl _machines = new();
    private readonly MainTabHeader _welcomeHeader = new();
    private readonly TextBlock _welcomeText = new();
    private readonly IReadOnlyList<IEmulationModule> _modules;
    private readonly EmulationConfigurationSelection _selection;
    private readonly Dictionary<(string ModuleId, Guid Id), TabItem> _openMachines = [];
    private bool _selectorExpanded = true;
    private bool _selectorRendering;
    private AppSettings _settings = new();
    private Point _tabDragStart;
    private TabItem? _draggedMachineTab;
    private Point _tabDragOffset;
    private MachineTabDragAdorner? _tabDragAdorner;

    public EmulationSection() : this(EmulationModuleRegistry.Modules) { }

    internal EmulationSection(IReadOnlyList<IEmulationModule> modules)
    {
        _modules = modules;
        _selection = new(modules);
        AutomationProperties.SetName(_open, LocExtension.Get(ControlVisualConstants.OpenMachineResource));
        AutomationProperties.SetName(_machines, LocExtension.Get(ControlVisualConstants.MachinesResource));
        _open.Content = LocExtension.Get(ControlVisualConstants.OpenMachineResource);
        _open.Click += OpenSelectedMachine;
        _selectorRows.BrandSelected += SelectModule;
        _selectorRows.MachineSelected += SelectMachine;
        _selectorRows.MachineOpened += (module, definition) =>
        {
            var selected = _selection.Find(module.Id, definition.Id);
            if (selected is null) return;
            _selection.Select(module, definition.Id, selected.Configuration.Id);
            RefreshSelector();
            OpenSelectedMachine(_selectorRows, new RoutedEventArgs());
        };
        _selectorToggle.Click += ToggleSelector;
        _machines.SelectionChanged += ActiveMachineTabChanged;
        _machines.AllowDrop = true;
        _machines.PreviewMouseLeftButtonDown += MachineTabMouseDown;
        _machines.PreviewMouseMove += MachineTabMouseMove;
        _machines.DragOver += MachineTabDragOver;
        _machines.Drop += MachineTabDrop;
        Content = BuildContent();
        Loaded += async (_, _) =>
        {
            DetachConfigurationEvents();
            EmulationConfigurationNotifications.ConfigurationSaved += ConfigurationSaved;
            EmulationConfigurationNotifications.VideoConfigurationChanged += VideoConfigurationChanged;
            EmulationConfigurationNotifications.ConfigurationDeleted += ReloadConfigurationsAsync;
            EmulationConfigurationNotifications.ConfigurationDeleting += CloseDeletedConfigurationAsync;
            await ReloadConfigurationsAsync();
        };
        Unloaded += (_, _) => DetachConfigurationEvents();
    }

    private void DetachConfigurationEvents()
    {
        EmulationConfigurationNotifications.ConfigurationSaved -= ConfigurationSaved;
        EmulationConfigurationNotifications.VideoConfigurationChanged -= VideoConfigurationChanged;
        EmulationConfigurationNotifications.ConfigurationDeleted -= ReloadConfigurationsAsync;
        EmulationConfigurationNotifications.ConfigurationDeleting -= CloseDeletedConfigurationAsync;
    }

    public void Configure(AppSettings settings) => _settings = settings;

    internal void RefreshLocalizedContent()
    {
        _selectorCollapsedText.Text = LocExtension.Get(ControlVisualConstants.ConfigurationSelectorResource);
        var openText = LocExtension.Get(ControlVisualConstants.OpenMachineResource);
        _open.Content = openText;
        AutomationProperties.SetName(_open, openText);
        UpdateSelectorToggle();
        _welcomeHeader.Text = LocExtension.Get(ControlVisualConstants.WelcomeTabResource);
        _welcomeText.Text = LocExtension.Get(ControlVisualConstants.WelcomeResource);
        foreach (var item in _openMachines)
        {
            if (item.Value.Header is not StackPanel header) continue;
            var title = header.Children.OfType<TextBlock>().FirstOrDefault(text => !Equals(text.FontFamily, ControlVisualConstants.IconFont));
            var machine = item.Value.Tag as EmulationMachineRuntime;
            if (title is not null && machine is not null) title.Text = RuntimeDisplayName(machine);
        }
        RefreshSelector();
        _ = ReloadConfigurationsAsync();
    }
}
