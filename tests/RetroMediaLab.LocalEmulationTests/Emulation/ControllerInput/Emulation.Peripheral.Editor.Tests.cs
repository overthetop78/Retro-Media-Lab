using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using RetroMediaLab.App.Enums.Input;
using RetroMediaLab.App.ViewModels.Input;
using RetroMediaLab.App.Views.Controls.Emulation.Input;
using RetroMediaLab.Tests.Application.TestInfrastructure;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

[Collection("WPF")]
public sealed class EmulationPeripheralEditorTests(StaExecutionScenarios sta)
{
    [Theory]
    [InlineData("Keyboard:A", "Keyboard:A", InputBindingState.Valid, false)]
    [InlineData("Keyboard:A", "Keyboard:A", InputBindingState.Conflict, true)]
    [InlineData("Keyboard:A", "Keyboard:A", InputBindingState.Reserved, true)]
    [InlineData("Keyboard:B", "Keyboard:A", InputBindingState.Valid, true)]
    [InlineData("", "Keyboard:A", InputBindingState.Unassigned, true)]
    [InlineData("", "", InputBindingState.Unassigned, true)]
    public void VisibilityFollowsEffectiveBindingAndValidation(string binding, string fallback, InputBindingState state, bool visible)
    {
        var row = new InputBindingRow("A", "A", binding, fallback);
        row.SetState(state);
        Assert.Equal(visible, row.IsVisible);
        Assert.Equal(binding != fallback, row.IsCustomized);
        var notifications = new List<string?>();
        row.PropertyChanged += (_, args) => notifications.Add(args.PropertyName);
        row.IsExplicitlyVisible = true;
        Assert.True(row.IsVisible);
        Assert.Contains(nameof(row.IsVisible), notifications);
    }

    [Fact]
    public Task DefaultRowsStayInMemoryAndCanBeAddedWithoutCapture() => sta.Run(() =>
    {
        var editor = new InputBindingEditor();
        try
        {
            editor.SetRows([new("A", "A", "Keyboard:A", "A"), new("B", "B", "Keyboard:B", "B")], null);
            var list = (ListBox)editor.FindName("BindingsList");
            var available = (ComboBox)editor.FindName("AvailableBindings");
            var add = (Button)editor.FindName("AddBindingButton");
            var search = (TextBox)editor.FindName("SearchBox");
            Assert.Equal(2, editor.Rows.Count);
            Assert.Empty(list.Items);
            Assert.Equal(2, available.Items.Count);
            search.Text = "no-match";
            available.SelectedItem = editor.Rows[0];
            add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Single(list.Items);
            Assert.Same(editor.Rows[0], list.SelectedItem);
            Assert.Single(available.Items);
            Assert.Equal("", search.Text);
            Assert.False(editor.CapturePhysicalSourceDown("Mouse:Left"));
            Assert.Equal("Keyboard:A", editor.Rows[0].Binding);
        }
        finally { Release(editor); }
    });

    [Fact]
    public Task ClearAndRestoreAreDifferentAndConflictingDefaultsStayVisible() => sta.Run(() =>
    {
        var editor = new InputBindingEditor();
        try
        {
            editor.SetRows([new("A", "A", "Keyboard:A", "A"), new("B", "B", "Keyboard:B", "B")], null);
            var list = (ListBox)editor.FindName("BindingsList");
            var available = (ComboBox)editor.FindName("AvailableBindings");
            var changes = 0;
            editor.BindingsChanged += (_, _) => changes++;
            editor.SelectBinding("A");
            Click(editor, "ClearClicked", editor.Rows[0]);
            Assert.Equal("", editor.Rows[0].Binding);
            Assert.Single(list.Items);
            Click(editor, "RestoreDefaultClicked", editor.Rows[0]);
            Assert.Equal("Keyboard:A", editor.Rows[0].Binding);
            Assert.Empty(list.Items);
            Assert.Equal(2, available.Items.Count);
            Assert.Equal(2, changes);
            editor.SetReservedBindings(["Keyboard:A"]);
            Assert.Single(list.Items);
            Assert.Same(editor.Rows[0], list.Items[0]);
            Assert.Single(available.Items);
            editor.SetRows([new("A", "A", "Keyboard:A", "A"), new("B", "B", "Keyboard:A", "B")], null);
            Assert.Equal(2, list.Items.Count);
            Assert.Empty(available.Items);
            Assert.Equal(2, editor.Rows.Count);
        }
        finally { Release(editor); }
    });

    private static void Click(InputBindingEditor editor, string method, InputBindingRow row)
        => typeof(InputBindingEditor).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(editor, [new Button { Tag = row }, new RoutedEventArgs()]);

    [Fact]
    public Task GlobalConflictsRevealDefaultRowsAndCanBeCleared() => sta.Run(() =>
    {
        var editor = new InputBindingEditor();
        try
        {
            editor.SetRows([new("A", "A", "Keyboard:A", "A")], null);
            var list = (ListBox)editor.FindName("BindingsList");
            Assert.Empty(list.Items);
            var target = new EmulationPeripheralBindingTarget("Port", "Pad", "A");
            editor.ApplyConfigurationConflicts("Port", "Pad", [new(EmulationPeripheralBindingConflictKind.Duplicate, target, "Keyboard:A")]);
            Assert.Single(list.Items);
            Assert.True(editor.HasErrors);
            Assert.Equal(InputBindingState.Conflict, editor.Rows[0].State);
            editor.ApplyConfigurationConflicts("Port", "Pad", [new(EmulationPeripheralBindingConflictKind.Reserved, target, "Keyboard:A"),
                new(EmulationPeripheralBindingConflictKind.Invalid, target, "Keyboard:A")]);
            Assert.Equal(InputBindingState.Invalid, editor.Rows[0].State);
            Assert.True(editor.HasErrors);
            editor.ApplyConfigurationConflicts("Port", "Pad", [new(EmulationPeripheralBindingConflictKind.Invalid, target with { PortId = "Other" }, "Keyboard:A")]);
            Assert.Empty(list.Items);
            Assert.False(editor.HasErrors);
        }
        finally { Release(editor); }
    });

    private static void Release(InputBindingEditor editor)
    {
        try { editor.CancelPendingCapture(); editor.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent)); }
        finally { editor.SetRows([], null); editor.Content = null; editor.DataContext = null; }
    }
}
