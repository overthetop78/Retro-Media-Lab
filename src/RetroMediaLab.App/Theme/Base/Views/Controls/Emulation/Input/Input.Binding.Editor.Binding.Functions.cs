using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.App.Enums.Input;
using RetroMediaLab.App.ViewModels.Input;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace RetroMediaLab.App.Views.Controls.Emulation.Input;

public partial class InputBindingEditor
{
    private void ClearClicked(
        object sender,
        RoutedEventArgs e)
    {
        if (sender is not Button { Tag: InputBindingRow row })
            return;

        CancelCapture();

        row.Binding = string.Empty;

        ValidateBindings();

        BindingsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RestoreDefaultClicked(
        object sender,
        RoutedEventArgs e)
    {
        if (sender is not Button { Tag: InputBindingRow row })
            return;

        CancelCapture();

        _bindings.RestoreDefault(row);

        ValidateBindings();

        BindingsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RestoreDefaultsClicked(
        object sender,
        RoutedEventArgs e)
    {
        CancelCapture();

        _bindings.RestoreDefaults();

        ValidateBindings();

        BindingsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ClearConflictsClicked(
        object sender,
        RoutedEventArgs e)
    {
        CancelCapture();

        _bindings.ClearConflicts();

        ValidateBindings();

        BindingsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void AddBindingClicked(
        object sender,
        RoutedEventArgs e)
    {
        if (AvailableBindings.SelectedItem
            is not InputBindingRow row)
        {
            return;
        }

        CancelCapture();

        SelectBinding(row.Id);
    }

    private void SearchChanged(
        object sender,
        TextChangedEventArgs e)
    {
        if (BindingsList is null
            || SearchBox is null)
        {
            return;
        }

        RefreshBindingPresentation();
    }

    private void RefreshBindingPresentation()
    {
        var query = SearchBox.Text.Trim();

        var view = CollectionViewSource.GetDefaultView(
            _bindings.Rows);

        view.Filter = item =>
            item is InputBindingRow row
            && row.IsVisible
            && (
                query.Length == 0
                || row.Label.Contains(
                    query,
                    StringComparison.CurrentCultureIgnoreCase)
                || row.Binding.Contains(
                    query,
                    StringComparison.CurrentCultureIgnoreCase)
            );

        view.Refresh();

        RefreshAvailableBindings();
    }

    private void RefreshAvailableBindings()
    {
        if (AvailableBindings is null
            || AddBindingButton is null)
        {
            return;
        }

        var hidden = _bindings.GetHiddenRows();

        var selectedId =
            (AvailableBindings.SelectedItem as InputBindingRow)?.Id;

        AvailableBindings.ItemsSource = hidden;

        AvailableBindings.SelectedItem =
            hidden.FirstOrDefault(row =>
                string.Equals(
                    row.Id,
                    selectedId,
                    StringComparison.Ordinal))
            ?? hidden.FirstOrDefault();

        AvailableBindings.IsEnabled = hidden.Count > 0;
        AddBindingButton.IsEnabled = hidden.Count > 0;
    }

    private void ValidateBindings()
    {
        _bindings.Validate();

        RefreshBindingPresentation();

        RefreshAnalogSelections();
    }
    internal void ApplyConfigurationConflicts(
        string portId,
        string peripheralId,
        IReadOnlyList<EmulationPeripheralBindingConflict> conflicts)
    {
        foreach (var row in _bindings.Rows)
        {
            var relevant = conflicts.Where(conflict =>
                !conflict.Target.IsAxis
                && string.Equals(
                    conflict.Target.PortId,
                    portId,
                    StringComparison.Ordinal)
                && string.Equals(
                    conflict.Target.PeripheralId,
                    peripheralId,
                    StringComparison.Ordinal)
                && string.Equals(
                    conflict.Target.CommandId,
                    row.Id,
                    StringComparison.Ordinal));

            InputBindingState? state = null;

            foreach (var conflict in relevant)
            {
                var candidate = conflict.Kind switch
                {
                    EmulationPeripheralBindingConflictKind.Invalid
                        => InputBindingState.Invalid,

                    EmulationPeripheralBindingConflictKind.Reserved
                        => InputBindingState.Reserved,

                    _ => InputBindingState.Conflict
                };

                if (candidate == InputBindingState.Invalid)
                {
                    state = candidate;
                    break;
                }

                if (state is null
                    || candidate == InputBindingState.Reserved)
                {
                    state = candidate;
                }
            }

            row.SetConfigurationState(state);
        }

        ValidateBindings();
    }
}
