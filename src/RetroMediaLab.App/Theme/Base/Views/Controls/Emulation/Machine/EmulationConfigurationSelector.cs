using RetroMediaLab.App.Constants.Controls.Visual;
using RetroMediaLab.App.Functions.Views.Emulation.Machine;
using RetroMediaLab.App.Localization.Extensions;
using RetroMediaLab.Emulation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace RetroMediaLab.App.Views.Controls.Emulation.Machine;

internal sealed class EmulationConfigurationSelector : UserControl
{
    private readonly TextBlock _brandLabel = new();
    private readonly TextBlock _machineLabel = new();
    private readonly WrapPanel _brands = new() { Margin = new Thickness(0, 2, 0, 2) };
    private readonly StackPanel _machines = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
    private readonly ScrollViewer _machineScroll = new()
    {
        HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
        VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
        CanContentScroll = false,
        PanningMode = PanningMode.HorizontalOnly
    };
    private readonly Button _previousMachines = ScrollButton("\uE76B");
    private readonly Button _nextMachines = ScrollButton("\uE76C");

    internal event Action<IEmulationModule>? BrandSelected;
    internal event Action<IEmulationModule, EmulationMachineDefinition>? MachineSelected;
    internal event Action<IEmulationModule, EmulationMachineDefinition>? MachineOpened;

    internal EmulationConfigurationSelector()
    {
        Content = new StackPanel
        {
            Children = { Row(_brandLabel, _brands), Row(_machineLabel, MachineStrip()) }
        };
    }

    internal void SetItems(IReadOnlyList<IEmulationModule> modules, IEmulationModule? selectedModule,
        IReadOnlyList<EmulationMachineDefinition> machines, string? selectedMachineId)
    {
        Label(_brandLabel, _brands, ControlVisualConstants.ConfigurationBrandResource);
        Label(_machineLabel, _machines, ControlVisualConstants.ConfigurationMachineResource);
        ConfigureScrollButton(_previousMachines, "Emulation.Controller.Action.Left");
        ConfigureScrollButton(_nextMachines, "Emulation.Controller.Action.Right");
        _brands.Children.Clear();
        _machines.Children.Clear();
        foreach (var module in modules)
        {
            var image = EmulationAssetFunctions.Load(module.BrandImagePath);
            if (image is null) continue;
            var button = EmulationSelectorButtonFunctions.Create(
                LocExtension.GetForModule(module, module.DisplayResourceKey), image, selectedModule?.Id == module.Id);
            button.Click += (_, _) => BrandSelected?.Invoke(module);
            _brands.Children.Add(button);
        }
        if (selectedModule is null) return;
        foreach (var machine in machines)
        {
            var image = EmulationAssetFunctions.Load(machine.ImagePath);
            if (image is null) continue;
            var button = EmulationSelectorButtonFunctions.Create(
                LocExtension.GetForModule(selectedModule, machine.DisplayResourceKey), image, machine.Id == selectedMachineId);
            button.Click += (_, _) => MachineSelected?.Invoke(selectedModule, machine);
            button.MouseDoubleClick += (_, args) =>
            {
                args.Handled = true;
                MachineOpened?.Invoke(selectedModule, machine);
            };
            _machines.Children.Add(button);
        }
    }

    private Grid MachineStrip()
    {
        var strip = new Grid();
        strip.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        strip.ColumnDefinitions.Add(new ColumnDefinition());
        strip.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _machineScroll.Content = _machines;
        Grid.SetColumn(_machineScroll, 1);
        Grid.SetColumn(_nextMachines, 2);
        strip.Children.Add(_previousMachines);
        strip.Children.Add(_machineScroll);
        strip.Children.Add(_nextMachines);
        _previousMachines.Click += (_, _) => _machineScroll.PageLeft();
        _nextMachines.Click += (_, _) => _machineScroll.PageRight();
        _machineScroll.ScrollChanged += (_, _) =>
        {
            _previousMachines.Visibility = _machineScroll.HorizontalOffset > 0
                ? Visibility.Visible : Visibility.Hidden;
            _nextMachines.Visibility = _machineScroll.HorizontalOffset < _machineScroll.ScrollableWidth
                ? Visibility.Visible : Visibility.Hidden;
        };
        return strip;
    }

    private static Button ScrollButton(string glyph) => new()
    {
        Content = new TextBlock { Text = glyph, FontFamily = ControlVisualConstants.IconFont, FontSize = 16 },
        Width = 28,
        Height = 40,
        MinWidth = 0,
        MinHeight = 0,
        Padding = new Thickness(0),
        Margin = new Thickness(2, 0, 2, 0),
        VerticalAlignment = VerticalAlignment.Center,
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Visibility = Visibility.Hidden
    };

    private static void ConfigureScrollButton(Button button, string resource)
    {
        var text = LocExtension.Get(resource);
        button.ToolTip = text;
        AutomationProperties.SetName(button, text);
    }

    private static DockPanel Row(TextBlock label, FrameworkElement images)
    {
        var row = new DockPanel { MinHeight = 56 };
        DockPanel.SetDock(label, Dock.Left);
        row.Children.Add(label);
        row.Children.Add(images);
        return row;
    }

    private static void Label(TextBlock label, Panel panel, string key)
    {
        label.Text = LocExtension.Get(key);
        label.VerticalAlignment = VerticalAlignment.Top;
        label.Margin = new Thickness(0, 11, 12, 5);
        label.FontWeight = FontWeights.SemiBold;
        AutomationProperties.SetName(panel, label.Text);
    }
}
