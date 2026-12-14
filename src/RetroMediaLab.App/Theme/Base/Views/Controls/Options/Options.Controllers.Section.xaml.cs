using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;
using RetroMediaLab.Infrastructure.Hardware.Input.Services;
using RetroMediaLab.App.Enums.Input.ControllerVisualization;
using RetroMediaLab.Infrastructure.Hardware.Input.Interfaces;
using RetroMediaLab.App.Services.Input.Controllers;

using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.App.ViewModels.Input;
using RetroMediaLab.App.Presenters.Input;
using RetroMediaLab.App.Localization.Extensions;
using RetroMediaLab.App.Services.Logging;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace RetroMediaLab.App.Views.Controls.Options;

public partial class OptionsControllersSection : UserControl
{
    private readonly GameInputPeripheralProjection
        _physicalProjection = new();

    private PeripheralPhysicalMapping?
        _physicalMapping;


    private readonly DispatcherTimer _timer;
    private readonly IGameInputControllerSource _source;
    private readonly Action<Exception, string> _errorLogger;
    private readonly ControllerInputRows _controlRows = new();
    private readonly IPeripheralProfileStore _profiles;
    private readonly Func<int, Task> _delay;
    private IReadOnlyList<GameInputDeviceDescriptor> _devices = [];
    private GameInputDeviceDescriptor? _selectedDevice;
    private GameInputLiveState? _lastState;
    private bool _updatingSelectors;
    private bool _updatingAnalogSettings;
    private bool _refreshingState;
    private bool _testingRumble;
    private int _deviceRefreshVersion;
    private int _physicalSelectionVersion;
    private DateTime _nextDevicePollUtc;
    private string? _lastLoggedFailure;

    public OptionsControllersSection() : this(WindowsControllerSource.Instance) { }

    internal OptionsControllersSection(
        IGameInputControllerSource source,
        Action<Exception, string>? errorLogger = null,
        IPeripheralProfileStore? profiles = null,
        Func<int, Task>? delay = null)
    {
        _source = source;
        _profiles = profiles ?? new PeripheralProfileStore();
        _delay = delay ?? Task.Delay;

        _errorLogger = errorLogger
            ?? ((exception, context) =>
                ErrorLog.Write(exception, context));

        InitializeComponent();
        Visualizer.Mode = PeripheralVisualizationMode.Physical;

        ControlsGrid.ItemsSource = _controlRows.Items;

        _timer = new DispatcherTimer(
            DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };

        _timer.Tick += Timer_Tick;

        _source.StartMonitoring();

        RefreshModelChoices();
    }

    internal bool? PresentationVisibility { get; private set; }
    private bool PresentationIsVisible => PresentationVisibility ?? IsVisible;
    private bool PresentationIsLoaded => PresentationVisibility.HasValue || IsLoaded;

    internal void SetPresentationVisibility(bool? visible)
    {
        if (PresentationVisibility == visible) return;
        PresentationVisibility = visible;
        Section_IsVisibleChanged(this, new DependencyPropertyChangedEventArgs());
    }

    internal void CommitPresentationDeadZones() => SaveAnalogDeadZones();

    internal void RefreshLocalizedContent()
    {
        RefreshModelChoices();
        UpdateDetectionStatus();
        UpdateDescriptor();
        if (_lastState is not null)
        {
            RebuildControlLabels(_lastState);
            AnalogValuesList.ItemsSource = GameInputDescriptorPresenter.Analog(_lastState);
        }
    }

    private async void Section_Loaded(object sender, RoutedEventArgs e)
    {
        if (!PresentationIsVisible) return;
        await RefreshDevicesAsync(force: false);
        if (PresentationIsVisible) _timer.Start();
    }

    private void Section_Unloaded(object sender, RoutedEventArgs e)
    {
        _timer.Stop();
        Interlocked.Increment(ref _deviceRefreshVersion);
        StopRumble();
    }

    private async void Section_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!PresentationIsLoaded) return;
        if (PresentationIsVisible)
        {
            await RefreshDevicesAsync(force: false);
            if (PresentationIsVisible) _timer.Start();
        }
        else
        {
            _timer.Stop();
            Interlocked.Increment(ref _deviceRefreshVersion);
            StopRumble();
        }
    }

    private async void Timer_Tick(object? sender, EventArgs e)
    {
        if (!PresentationIsVisible) return;
        if (DateTime.UtcNow >= _nextDevicePollUtc)
        {
            _nextDevicePollUtc = DateTime.UtcNow.AddMilliseconds(250);
            RefreshDevicesFromCache();
        }
        await RefreshLiveStateAsync();
    }

    private async void Detect_Click(object sender, RoutedEventArgs e) => await RefreshDevicesAsync(force: true);

    private sealed record ModelChoice(string? PeripheralId, string DisplayName);
    internal GameInputLiveState? PresentationLiveState => _lastState;
}
