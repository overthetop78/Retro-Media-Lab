using System.Windows;
using System.Windows.Controls;
using RetroMediaLab.App.Contracts.Emulation.Machine;
using RetroMediaLab.App.Functions.Views.Emulation.Settings;
using RetroMediaLab.App.Localization.Extensions;
using RetroMediaLab.Emulation;

namespace RetroMediaLab.App.Views.Controls.Emulation.Options;
internal sealed partial class EmulationModuleSettingsSection
{
    private string? _seriesFilter;
    private sealed record SeriesChoice(string Id, string DisplayName);
    private IEnumerable<EmulationMachineDefinition> CatalogRoots => _module.Machines.Where(machine => machine.CatalogGroupId is null);
    private string CreationMachineId(string id)
    {
        var children = _module.Machines.Where(machine => machine.CatalogGroupId == id).ToArray();
        return children.FirstOrDefault(machine => _session.HasSavedMachine(machine.Id))?.Id ?? children.FirstOrDefault()?.Id ?? id;
    }
    private string CatalogRootId(string id) => _module.Machines.First(machine => machine.Id == id).CatalogGroupId ?? id;

    private EmulationMachineSettings DescribeEditorSettings()
    {
        var settings = _module.Describe(_configuration.MachineId, _configuration);
        var machine = _module.Machines.First(item => item.Id == _configuration.MachineId);
        if (machine.CatalogGroupId is null) return settings;
        return settings with
        {
            Blocks = settings.Blocks.Select(block => block.Tab != EmulationMachineTab.General ? block : block with
            {
                Fields = block.Fields.Where(field => field.LabelResourceKey != "Emulation.Machine.Model"
                    && (_emulatorManagement is null || field.LabelResourceKey != "Emulation.Core.Emulator")).ToArray()
            }).Where(block => block.Tab != EmulationMachineTab.General || block.Fields.Count > 0).ToArray()
        };
    }

    /// <summary>Construit les filtres à partir des métadonnées du module, sans connaissance d'une famille matérielle.</summary>
    internal FrameworkElement? CreateMachineVariantView()
    {
        var current = _module.Machines.First(machine => machine.Id == _configuration.MachineId);
        var group = current.CatalogGroupId ?? current.Id;
        var children = _module.Machines.Where(machine => machine.CatalogGroupId == group).ToArray();
        if (children.Length == 0 || current.CatalogGroupId is null && _session.IsSaved(_configuration.Id)) return null;
        var seriesChoices = new[] { new SeriesChoice(string.Empty, LocExtension.Get("Emulation.Machine.AllSeries")) }
            .Concat(children.Select(machine => machine.CatalogSeriesResourceKey).OfType<string>().Distinct(StringComparer.Ordinal)
                .Select(key => new SeriesChoice(key, LocExtension.GetForModule(_module, key)))).ToArray();
        var series = new ComboBox { ItemsSource = seriesChoices, DisplayMemberPath = nameof(SeriesChoice.DisplayName), SelectedValuePath = nameof(SeriesChoice.Id), MinWidth = 160 };
        var models = new ComboBox { ItemTemplate = EmulationMachineChoiceLayout.CreateTemplate(), SelectedValuePath = "Definition.Id", MinWidth = 220 };
        series.SelectedValue = _seriesFilter ?? current.CatalogSeriesResourceKey ?? string.Empty;
        void PopulateModels()
        {
            var filter = (series.SelectedItem as SeriesChoice)?.Id ?? string.Empty;
            var choices = children.Where(machine => filter.Length == 0 || machine.CatalogSeriesResourceKey == filter).Select(CreateMachineChoice).ToArray();
            models.ItemsSource = choices;
            models.SelectedItem = choices.FirstOrDefault(choice => choice.Definition.Id == _configuration.MachineId) ?? choices.FirstOrDefault();
        }
        PopulateModels();
        series.SelectionChanged += (_, _) => { _seriesFilter = (series.SelectedItem as SeriesChoice)?.Id; PopulateModels(); };
        var changing = false;
        models.SelectionChanged += async (_, _) =>
        {
            if (changing || models.SelectedItem is not EmulationMachineChoice choice || choice.Definition.Id == _configuration.MachineId) return;
            changing = true; series.IsEnabled = models.IsEnabled = false;
            try
            {
                await ExecuteAsync(async () =>
                {
                    CaptureEditorValues();
                    await _session.SaveBeforeSwitchingAsync(_configuration, NotifyConfigurationSaved);
                    _configuration = _session.SelectForEditing(choice.Definition.Id);
                    RebuildEditor(); NotifyEditingContextChanged();
                });
            }
            finally { changing = false; series.IsEnabled = models.IsEnabled = true; }
        };
        return EmulationSettingsLayout.CompactForm(1,
            (LocExtension.Get("Emulation.Machine.Series"), (FrameworkElement)series),
            (LocExtension.Get("Emulation.Machine.Model"), (FrameworkElement)models));
    }
}
