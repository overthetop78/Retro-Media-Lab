using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace RetroMediaLab.App.Views.Controls.Options;

public partial class OptionsAudioSection : UserControl, IDisposable
{
    public OptionsAudioSection() => InitializeComponent();
    internal OptionsAudioSection(OptionsAudioSection source) : this() =>
        SetBinding(DataContextProperty, new Binding(nameof(DataContext)) { Source = source, Mode = BindingMode.OneWay });
    public void Dispose()
    {
        BindingOperations.ClearBinding(this, DataContextProperty);
        DataContext = null;
        Content = null;
    }
}
